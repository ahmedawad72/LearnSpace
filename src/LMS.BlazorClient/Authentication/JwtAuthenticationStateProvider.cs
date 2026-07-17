using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Components.Authorization;

namespace LMS.BlazorClient.Authentication;

public sealed class JwtAuthenticationStateProvider(BrowserTokenStore store) : AuthenticationStateProvider
{
    private string? _token;
    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        _token ??= await store.GetAsync();
        return CreateState(_token);
    }
    public async Task<string?> GetAccessTokenAsync() { _token ??= await store.GetAsync(); return _token; }
    public async Task SetTokenAsync(string token) { _token = token; await store.SetAsync(token); NotifyAuthenticationStateChanged(Task.FromResult(CreateState(token))); }
    public async Task ClearAsync() { _token = null; await store.ClearAsync(); NotifyAuthenticationStateChanged(Task.FromResult(CreateState(null))); }
    private static AuthenticationState CreateState(string? token)
    {
        if (string.IsNullOrWhiteSpace(token)) return new(new ClaimsPrincipal(new ClaimsIdentity()));
        try
        {
            var claims = ParseClaims(token).ToList(); var exp = claims.FirstOrDefault(c => c.Type == "exp")?.Value;
            if (long.TryParse(exp, out var seconds) && DateTimeOffset.FromUnixTimeSeconds(seconds) <= DateTimeOffset.UtcNow) return new(new ClaimsPrincipal(new ClaimsIdentity()));
            return new(new ClaimsPrincipal(new ClaimsIdentity(claims, "Bearer", "email", "role")));
        }
        catch { return new(new ClaimsPrincipal(new ClaimsIdentity())); }
    }
    private static IEnumerable<Claim> ParseClaims(string jwt)
    {
        var part = jwt.Split('.').ElementAtOrDefault(1) ?? throw new FormatException();
        var bytes = Convert.FromBase64String(part.Replace('-', '+').Replace('_', '/').PadRight((part.Length + 3) / 4 * 4, '='));
        using var document = JsonDocument.Parse(bytes);
        foreach (var property in document.RootElement.EnumerateObject())
        {
            if (property.Value.ValueKind == JsonValueKind.Array) foreach (var item in property.Value.EnumerateArray()) yield return new Claim(property.Name, item.GetString() ?? string.Empty);
            else yield return new Claim(property.Name, property.Value.ToString());
        }
    }
}
