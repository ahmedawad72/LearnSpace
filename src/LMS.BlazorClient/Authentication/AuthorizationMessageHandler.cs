using System.Net;
using System.Net.Http.Headers;
using LMS.BlazorClient.Services;

namespace LMS.BlazorClient.Authentication;

public sealed class AuthorizationMessageHandler(JwtAuthenticationStateProvider state, AuthApi authApi) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var token = await state.GetAccessTokenAsync();
        if (!string.IsNullOrEmpty(token)) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var response = await base.SendAsync(request, cancellationToken);
        if (response.StatusCode != HttpStatusCode.Unauthorized || string.IsNullOrEmpty(token)) return response;
        response.Dispose();
        if (!await authApi.TryRefreshAsync(cancellationToken)) { await state.ClearAsync(); return new HttpResponseMessage(HttpStatusCode.Unauthorized); }
        var retry = await CloneAsync(request, cancellationToken);
        retry.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await state.GetAccessTokenAsync());
        return await base.SendAsync(retry, cancellationToken);
    }
    private static async Task<HttpRequestMessage> CloneAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var clone = new HttpRequestMessage(request.Method, request.RequestUri);
        foreach (var header in request.Headers) clone.Headers.TryAddWithoutValidation(header.Key, header.Value);
        if (request.Content is not null) { var bytes = await request.Content.ReadAsByteArrayAsync(cancellationToken); clone.Content = new ByteArrayContent(bytes); foreach (var header in request.Content.Headers) clone.Content.Headers.TryAddWithoutValidation(header.Key, header.Value); }
        return clone;
    }
}
