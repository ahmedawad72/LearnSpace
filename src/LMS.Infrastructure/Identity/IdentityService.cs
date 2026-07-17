using System.Security.Cryptography;
using System.Text;
using AutoMapper;
using LMS.Application.Abstractions;
using LMS.Application.Interfaces;
using LMS.Domain.Entities;
using LMS.Infrastructure.Authentication;
using LMS.Shared.Contracts;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace LMS.Infrastructure.Identity;

public sealed class IdentityService(
    UserManager<AppUser> users,
    IUnitOfWork unitOfWork,
    IMapper mapper,
    IJwtProvider jwtProvider,
    IEmailSender emailSender,
    IConfiguration configuration,
    IOptions<JwtOptions> jwtOptions) : IIdentityService
{
    private readonly JwtOptions _jwtOptions = jwtOptions.Value;

    public async Task RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        if (await users.FindByEmailAsync(request.Email) is not null) 
            throw new InvalidOperationException("An account with that email already exists.");

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);

        var user = new AppUser
        { 
            UserName = request.Email,
            Email = request.Email,
            DisplayName = request.DisplayName,
            EmailConfirmed = false 
        };

        var create = await users.CreateAsync(user, request.Password);

        if (!create.Succeeded) 
            throw new InvalidOperationException(string.Join(" ", create.Errors.Select(x => x.Description)));
       
        var role = request.Role.Trim();
        
        var addRole = await users.AddToRoleAsync(user, role);
        
        if (!addRole.Succeeded) 
            throw new InvalidOperationException(string.Join(" ", addRole.Errors.Select(x => x.Description)));
        if (role == "Student")
        {
            var student = mapper.Map<Student>(request);
            student.IdentityUserId = user.Id;
            await unitOfWork.Repository<Student>().AddAsync(student, cancellationToken);
        }
        else if (role == "Tutor")
        {
            var tutor = mapper.Map<Tutor>(request);
            tutor.IdentityUserId = user.Id;
            await unitOfWork.Repository<Tutor>().AddAsync(tutor, cancellationToken);
        }
        else throw new InvalidOperationException("Unsupported role.");

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var identityToken = await users.GenerateEmailConfirmationTokenAsync(user);
        var encoded = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(identityToken));
        var clientUrl = configuration["Client:BaseUrl"]?.TrimEnd('/') ?? "https://localhost:57932";
        var confirmationUrl = $"{clientUrl}/confirm-email?userId={Uri.EscapeDataString(user.Id)}&token={Uri.EscapeDataString(encoded)}";
        await emailSender.SendEmailAsync(user.Email!, "Confirm your LMS account", $"<p>Confirm your account: <a href=\"{confirmationUrl}\">Confirm email</a></p>", cancellationToken);
    }

    public async Task ConfirmEmailAsync(ConfirmEmailRequest request, CancellationToken cancellationToken = default)
    {
        var user = await users.FindByIdAsync(request.UserId) ?? throw new InvalidOperationException("User was not found.");
        string token;
        try { token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(request.Token)); }
        catch (FormatException) { throw new InvalidOperationException("The email confirmation token is malformed."); }
        var result = await users.ConfirmEmailAsync(user, token);
        if (!result.Succeeded) throw new InvalidOperationException("The email confirmation link is invalid or expired.");
    }

    public async Task<AuthenticationResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var user = await users.FindByEmailAsync(request.Email);
        if (user is null || !await users.CheckPasswordAsync(user, request.Password)) throw new UnauthorizedAccessException("Invalid email or password.");
        if (!user.EmailConfirmed) throw new InvalidOperationException("Confirm your email before signing in.");
        return await IssueTokensAsync(user, cancellationToken);
    }

    public async Task<AuthenticationResult> RefreshAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        var hash = Hash(refreshToken);
        var stored = await unitOfWork.Repository<RefreshToken>().SingleOrDefaultAsync(x => x.TokenHash == hash, cancellationToken);
        if (stored is null || !stored.IsActive) throw new UnauthorizedAccessException("Refresh token is invalid or expired.");
        var user = await users.FindByIdAsync(stored.UserId) ?? throw new UnauthorizedAccessException("User no longer exists.");
        stored.RevokedUtc = DateTimeOffset.UtcNow; // rotation prevents replay.
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await IssueTokensAsync(user, cancellationToken);
    }

    public async Task LogoutAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        var stored = await unitOfWork.Repository<RefreshToken>().SingleOrDefaultAsync(x => x.TokenHash == Hash(refreshToken), cancellationToken);
        if (stored is not null && stored.RevokedUtc is null) { stored.RevokedUtc = DateTimeOffset.UtcNow; await unitOfWork.SaveChangesAsync(cancellationToken); }
    }

    private async Task<AuthenticationResult> IssueTokensAsync(AppUser user, CancellationToken cancellationToken)
    {
        var refresh = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(64));
        await unitOfWork.Repository<RefreshToken>().AddAsync(new RefreshToken { UserId = user.Id, TokenHash = Hash(refresh), ExpiresUtc = DateTimeOffset.UtcNow.AddDays(_jwtOptions.RefreshTokenDays) }, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        var roles = await users.GetRolesAsync(user);
        return new AuthenticationResult(jwtProvider.Create(user.Id, user.Email!, roles), refresh);
    }

    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
