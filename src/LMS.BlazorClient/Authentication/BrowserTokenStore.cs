using Microsoft.JSInterop;

namespace LMS.BlazorClient.Authentication;

public sealed class BrowserTokenStore(IJSRuntime js)
{
    private const string Key = "lms.access-token";
    public ValueTask<string?> GetAsync() => js.InvokeAsync<string?>("localStorage.getItem", Key);
    public ValueTask SetAsync(string token) => js.InvokeVoidAsync("localStorage.setItem", Key, token);
    public ValueTask ClearAsync() => js.InvokeVoidAsync("localStorage.removeItem", Key);
}
