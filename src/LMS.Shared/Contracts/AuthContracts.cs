namespace LMS.Shared.Contracts;

public sealed record RegisterRequest(string Email, string Password, string DisplayName, string Role);
public sealed record ConfirmEmailRequest(string UserId, string Token);
public sealed record LoginRequest(string Email, string Password);
public sealed record TokenResponse(string AccessToken, DateTimeOffset ExpiresUtc);
