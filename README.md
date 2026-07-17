# Learning Management System (LMS)

This is a .NET 9 learning-management-system foundation. It has a Blazor WebAssembly browser client, an ASP.NET Core API, SQL Server storage, ASP.NET Core Identity, JWT authentication, and email-confirmation registration.

The short version is:

```mermaid
flowchart LR
    Browser["Blazor client"] -->|"HTTP requests"| Api["LMS.Api"]
    Api -->|"use cases / contracts"| Application["LMS.Application"]
    Api -->|"service registration"| Infrastructure["LMS.Infrastructure"]
    Infrastructure -->|"EF Core + Identity"| Database[("SQL Server")]
    Application --> Domain["LMS.Domain"]
    Infrastructure --> Domain
    Browser --> Shared["LMS.Shared"]
    Api --> Shared
    Application --> Shared
```

## Start here

You do **not** need to understand every project before working on a feature. A useful rule is:

1. Put business data in `LMS.Domain`.
2. Put the feature's request/response models in `LMS.Shared`.
3. Put the feature's use case interface or command in `LMS.Application`.
4. Put database, Identity, email, and other external implementation details in `LMS.Infrastructure`.
5. Expose the feature from a controller in `LMS.Api` and call it from `LMS.BlazorClient`.

## Projects and responsibilities

| Project | Responsibility | It should not know about |
| --- | --- | --- |
| `LMS.Domain` | Core entities such as `Student`, `Tutor`, and `RefreshToken`. | EF Core, HTTP, Identity, SQL Server. |
| `LMS.Application` | Application contracts, CQRS commands, and interfaces such as `IUnitOfWork`. | Infrastructure implementation details. |
| `LMS.Infrastructure` | EF Core `AppDbContext`, repositories, Unit of Work, ASP.NET Identity, JWT creation, email, and AutoMapper profiles. | UI concerns. |
| `LMS.Shared` | Request/response DTOs and validators used across the API and client. | Database access. |
| `LMS.Api` | HTTP endpoints, authentication pipeline, dependency-injection composition, and error handling. | SQL queries and business workflow details. |
| `LMS.BlazorClient` | Pages, browser authentication state, and HTTP calls to the API. | Database and server-side Identity implementation. |

### Why split the system this way?

The split keeps the most changeable details at the outside of the application. For example, SQL Server could later be replaced without changing the domain entities or an API contract. It also makes features easier to test: an application service can receive fake interfaces instead of a real database.

The practical dependency direction is inward:

```text
API / Infrastructure / Blazor Client
              ↓
         Application
              ↓
            Domain
```

`Shared` holds DTOs that the browser and API both need; it is deliberately small and has no data-access code.

## Authentication flow

### Registration and confirmation

```mermaid
sequenceDiagram
    participant C as Blazor client
    participant A as AuthController
    participant M as MediatR command
    participant I as IdentityService
    participant U as Unit of Work
    participant D as SQL Server

    C->>A: POST /api/auth/register
    A->>M: RegisterUserCommand
    M->>I: RegisterAsync(request)
    I->>U: Begin transaction
    I->>D: Create Identity user and assign role
    I->>U: Add Student or Tutor profile
    U->>D: Save changes and commit
    I-->>C: Confirmation email is sent
    C->>A: POST /api/auth/confirm-email
    A->>I: ConfirmEmailAsync(request)
    I->>D: Mark email as confirmed
```

New users must confirm their email before they can sign in. During local development, `LoggingEmailSender` writes the confirmation link to the API log. Replace it with a real email provider before production.

### Login, refresh, and logout

1. The client sends an email and password to `POST /api/auth/login`.
2. `IdentityService` validates the password and confirmed-email state.
3. The API returns a short-lived JWT access token and stores a longer-lived refresh token in a secure, HTTP-only cookie.
4. The Blazor client attaches the access token to protected API calls.
5. When an access token expires, the client calls `POST /api/auth/refresh`; the server rotates the refresh token, which prevents replay of the old token.
6. Logout revokes the stored refresh token and deletes the cookie.

The access token is intentionally short-lived. The refresh token stays out of JavaScript because it is in an HTTP-only cookie.

## Request flow inside the API

For a typical API request, follow this path:

```text
HTTP request
  → Controller validates the DTO
  → MediatR command or application service
  → Infrastructure implementation
  → Repository / Unit of Work
  → AppDbContext
  → SQL Server
  → HTTP response DTO
```

`AuthController` is intentionally thin: it handles HTTP concerns such as status codes and cookies. `IdentityService` owns the registration/login workflow. This makes the workflow reusable without an HTTP controller and prevents controllers from becoming large business-logic classes.

## Data access: Repository and Unit of Work

### The parts

- `IRepository<TEntity>` is the generic interface for basic entity operations.
- `Repository<TEntity>` is the EF Core implementation over a `DbSet<TEntity>`.
- `IUnitOfWork` provides repositories, saves all pending changes, and can open a transaction.
- `UnitOfWork` uses one scoped `AppDbContext`, so every repository used during a single web request shares the same change tracker and transaction boundary.

Example usage:

```csharp
var tokenRepository = unitOfWork.Repository<RefreshToken>();
var token = await tokenRepository.SingleOrDefaultAsync(
    item => item.TokenHash == hash,
    cancellationToken);

await unitOfWork.SaveChangesAsync(cancellationToken);
```

### Why use these patterns?

They stop application services from depending directly on EF Core's `DbContext`. The service instead depends on `IUnitOfWork`, which is easier to replace with a test double and makes the save/transaction boundary obvious. The actual context is registered as scoped, so ASP.NET Core creates one context per request and disposes it at the end of that request.

Use `SaveChangesAsync` once after a logical set of changes. For workflows that must succeed or fail together—such as creating the Identity user, assigning the role, and creating the Student/Tutor profile—use `BeginTransactionAsync`.

## Dependency injection (DI)

All infrastructure registrations live in `LMS.Infrastructure/DependencyInjection.cs`; `Program.cs` activates them with:

```csharp
builder.Services.AddInfrastructure(builder.Configuration);
```

The important lifetimes are:

| Service | Lifetime | Why |
| --- | --- | --- |
| `AppDbContext`, `IRepository<>`, `IUnitOfWork`, `IIdentityService` | Scoped | One consistent data session per HTTP request. |
| `IJwtProvider` | Singleton | It is stateless after configuration is loaded. |
| `IMapper` | Managed by AutoMapper registration | Mapping configuration is built once and injected where needed. |

Classes such as `IdentityService` use C# primary-constructor syntax:

```csharp
public sealed class IdentityService(
    UserManager<AppUser> users,
    IUnitOfWork unitOfWork,
    IMapper mapper) : IIdentityService
{
    // ...
}
```

This **is constructor injection**; it is just the compact modern C# syntax. `sealed` means the class is not meant to be inherited. Tests should normally mock or fake `IIdentityService`, rather than subclass `IdentityService`.

## AutoMapper

AutoMapper is configured in `IdentityMappingProfile` and registered from `AddInfrastructure`.

It currently handles:

- `RegisterRequest` → `Student`
- `RegisterRequest` → `Tutor`
- `AuthenticationResult` → `TokenResponse`

Fields that must be created by the server—such as database IDs, creation timestamps, and the Identity user ID—are explicitly ignored in the profile and set by the service. This prevents a request from choosing security-sensitive or server-owned values.

Use AutoMapper for straightforward DTO/entity transformations. Keep calculations, validation rules, security decisions, and workflow steps in normal C# code where they are easier to see and reason about.

## Adding a new feature

As an example, to add a `Course` feature:

1. Add a `Course` entity to `LMS.Domain/Entities`.
2. Add a `DbSet<Course>` and EF configuration to `AppDbContext`, then create a migration.
3. Add `CourseRequest` and `CourseResponse` contracts to `LMS.Shared`.
4. Add a command/query and any application interfaces to `LMS.Application`.
5. Implement the workflow in Infrastructure using `IUnitOfWork`.
6. Add AutoMapper maps only for simple request/entity/response conversion.
7. Add a controller endpoint in `LMS.Api`.
8. Add the client page and API call in `LMS.BlazorClient`.

## Run locally

1. Install SQL Server LocalDB, or provide your own SQL Server connection string through `ConnectionStrings__LmsDatabase`.
2. Set `Jwt__SigningKey` to a private value of at least 32 characters. Do not use the checked-in development value outside local development.
3. Set `Client__BaseUrl` and the Blazor client's `ApiBaseUrl` so the API and client use the same local URLs.
4. Trust the ASP.NET development certificate:

   ```powershell
   dotnet dev-certs https --trust
   ```

5. Run the API:

   ```powershell
   dotnet run --project src/LMS.Api --urls https://localhost:5001
   ```

6. Run the client in another terminal:

   ```powershell
   dotnet run --project src/LMS.BlazorClient --urls https://localhost:5002
   ```

In Development, the API creates the database schema and seeds the `Student` and `Tutor` roles. In production, apply reviewed EF migrations in deployment, use a secret store for credentials and signing keys, and replace the logging email sender.

## Useful file map

```text
src/
├── LMS.Domain/Entities/                 Core data model
├── LMS.Application/Abstractions/        Service contracts
├── LMS.Application/Interfaces/          Repository and Unit of Work contracts
├── LMS.Infrastructure/Persistence/      EF Core context, repository, Unit of Work
├── LMS.Infrastructure/Identity/         Identity service and AutoMapper profile
├── LMS.Infrastructure/DependencyInjection.cs
├── LMS.Api/Controllers/AuthController.cs
└── LMS.BlazorClient/                    Browser pages, token state, API client
```
