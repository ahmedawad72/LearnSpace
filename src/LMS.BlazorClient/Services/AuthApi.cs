using System.Net.Http.Json;
using System.Net.Http;
using LMS.BlazorClient.Authentication;
using LMS.Shared.Contracts;
using Microsoft.AspNetCore.Components.WebAssembly.Http;

namespace LMS.BlazorClient.Services;

public sealed class AuthApi(IHttpClientFactory clients, JwtAuthenticationStateProvider state)
{
    private HttpClient Client => clients.CreateClient("auth");
    public async Task<string?> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var message = new HttpRequestMessage(HttpMethod.Post, "api/auth/login") { Content = JsonContent.Create(request) };
        message.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);
        var response = await Client.SendAsync(message, cancellationToken);
        if (!response.IsSuccessStatusCode) return await ErrorAsync(response);
        var token = await response.Content.ReadFromJsonAsync<TokenResponse>(cancellationToken);
        if (token is null) return "The server returned no access token.";
        await state.SetTokenAsync(token.AccessToken); return null;
    }
    public async Task<string?> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        var response = await Client.PostAsJsonAsync("api/auth/register", request, cancellationToken);
        return response.IsSuccessStatusCode ? null : await ErrorAsync(response);
    }
    public async Task<string?> ConfirmEmailAsync(ConfirmEmailRequest request, CancellationToken cancellationToken = default)
    {
        var response = await Client.PostAsJsonAsync("api/auth/confirm-email", request, cancellationToken);
        return response.IsSuccessStatusCode ? null : await ErrorAsync(response);
    }
    public async Task<bool> TryRefreshAsync(CancellationToken cancellationToken = default)
    {
        var message = new HttpRequestMessage(HttpMethod.Post, "api/auth/refresh"); 
        message.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);
        var response = await Client.SendAsync(message, cancellationToken);
        if (!response.IsSuccessStatusCode) return false;
        var token = await response.Content.ReadFromJsonAsync<TokenResponse>(cancellationToken);
        if (token is null) return false; await state.SetTokenAsync(token.AccessToken); return true;
    }
    public async Task LogoutAsync(CancellationToken cancellationToken = default)
    {
        var message = new HttpRequestMessage(HttpMethod.Post, "api/auth/logout");
        message.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);
        await Client.SendAsync(message, cancellationToken); await state.ClearAsync();
    }
    private static async Task<string> ErrorAsync(HttpResponseMessage response) => $"Request failed ({(int)response.StatusCode}): {await response.Content.ReadAsStringAsync()}";
}
