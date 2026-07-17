using LMS.BlazorClient;
using LMS.BlazorClient.Authentication;
using LMS.BlazorClient.Services;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
var apiBase = builder.Configuration["ApiBaseUrl"] ?? "https://localhost:5001/";
builder.Services.AddScoped<BrowserTokenStore>();
builder.Services.AddScoped<JwtAuthenticationStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<JwtAuthenticationStateProvider>());
builder.Services.AddAuthorizationCore();
builder.Services.AddHttpClient("auth", client => client.BaseAddress = new Uri(apiBase));
builder.Services.AddScoped<AuthApi>(); builder.Services.AddScoped<AuthorizationMessageHandler>();
builder.Services.AddHttpClient("api", client => client.BaseAddress = new Uri(apiBase)).AddHttpMessageHandler<AuthorizationMessageHandler>();
builder.Services.AddScoped(sp => sp.GetRequiredService<IHttpClientFactory>().CreateClient("api"));
await builder.Build().RunAsync();
