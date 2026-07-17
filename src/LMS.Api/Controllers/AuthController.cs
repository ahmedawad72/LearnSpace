using AutoMapper;
using LMS.Application.Abstractions;
using LMS.Application.Cqrs;
using LMS.Infrastructure.Authentication;
using LMS.Shared.Contracts;
using LMS.Shared.Validation;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace LMS.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(IMediator mediator, IIdentityService identityService, IMapper mapper, IOptions<JwtOptions> jwtOptions) : ControllerBase
{
    private const string RefreshCookie = "lms.refresh";
    private readonly JwtOptions _jwtOptions = jwtOptions.Value;

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        var validation = await new RegisterRequestValidator().ValidateAsync(request, cancellationToken);
        if (!validation.IsValid) return BadRequest(new ValidationProblemDetails(validation.ToDictionary()));
        await mediator.Send(new RegisterUserCommand(request), cancellationToken);
        return Accepted(new { message = "Registration successful. Check your email to confirm the account." });
    }

    [HttpPost("confirm-email")]
    public async Task<IActionResult> ConfirmEmail(ConfirmEmailRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.UserId) || string.IsNullOrWhiteSpace(request.Token)) return BadRequest(new { message = "UserId and token are required." });
        await identityService.ConfirmEmailAsync(request, cancellationToken);
        return Ok(new { message = "Email confirmed. You can now sign in." });
    }

    [HttpPost("login")]
    public async Task<ActionResult<TokenResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var validation = await new LoginRequestValidator().ValidateAsync(request, cancellationToken);
        if (!validation.IsValid) return BadRequest(new ValidationProblemDetails(validation.ToDictionary()));
        var result = await identityService.LoginAsync(request, cancellationToken);
        WriteRefreshCookie(result.RefreshToken);
        return Ok(mapper.Map<TokenResponse>(result));
    }

    [HttpPost("refresh")]
    public async Task<ActionResult<TokenResponse>> Refresh(CancellationToken cancellationToken)
    {
        if (!Request.Cookies.TryGetValue(RefreshCookie, out var refresh)) return Unauthorized();
        var result = await identityService.RefreshAsync(refresh, cancellationToken);
        WriteRefreshCookie(result.RefreshToken);
        return Ok(mapper.Map<TokenResponse>(result));
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        if (Request.Cookies.TryGetValue(RefreshCookie, out var refresh)) await identityService.LogoutAsync(refresh, cancellationToken);
        Response.Cookies.Delete(RefreshCookie, new CookieOptions { HttpOnly = true, Secure = true, SameSite = SameSiteMode.Strict, Path = "/api/auth" });
        return NoContent();
    }

    private void WriteRefreshCookie(string token) => Response.Cookies.Append(RefreshCookie, token, new CookieOptions
    {
        HttpOnly = true, Secure = true, SameSite = SameSiteMode.Strict, Path = "/api/auth",
        Expires = DateTimeOffset.UtcNow.AddDays(_jwtOptions.RefreshTokenDays), IsEssential = true
    });
}

internal static class ValidationExtensions
{
    public static IDictionary<string, string[]> ToDictionary(this FluentValidation.Results.ValidationResult result) => result.Errors
        .GroupBy(x => x.PropertyName).ToDictionary(g => g.Key, g => g.Select(x => x.ErrorMessage).ToArray());
}
