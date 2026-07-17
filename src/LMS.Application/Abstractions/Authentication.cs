using LMS.Shared.Contracts;

namespace LMS.Application.Abstractions;

public interface IIdentityService
{
    Task RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);
    Task ConfirmEmailAsync(ConfirmEmailRequest request, CancellationToken cancellationToken = default);
    Task<AuthenticationResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
    Task<AuthenticationResult> RefreshAsync(string refreshToken, CancellationToken cancellationToken = default);
    Task LogoutAsync(string refreshToken, CancellationToken cancellationToken = default);
}

public interface IEmailSender { Task SendEmailAsync(string email, string subject, string htmlBody, CancellationToken cancellationToken = default); }
public interface IJwtProvider { JwtToken Create(string userId, string email, IEnumerable<string> roles); }

public sealed record JwtToken(string AccessToken, DateTimeOffset ExpiresUtc);
public sealed record AuthenticationResult(JwtToken Jwt, string RefreshToken);
