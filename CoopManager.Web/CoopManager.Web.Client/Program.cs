using CoopManager.Web.Client;
using CoopManager.Web.Client.Auth;
using CoopManager.Web.Client.Services;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

var apiBaseUrl = builder.Configuration["ApiSettings:BaseUrl"]
                 ?? throw new InvalidOperationException("ApiSettings:BaseUrl is not configured.");

builder.Services.AddAuthorizationCore();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<WasmJwtAuthenticationStateProvider>();
builder.Services.AddScoped<IJwtTokenStore>(sp =>
    sp.GetRequiredService<WasmJwtAuthenticationStateProvider>());
builder.Services.AddScoped<AuthenticationStateProvider>(sp =>
    sp.GetRequiredService<WasmJwtAuthenticationStateProvider>());

builder.Services.AddHttpClient("CoopApi", client =>
    {
        client.BaseAddress = new Uri(apiBaseUrl);
    });

builder.Services.AddScoped(sp =>
    sp.GetRequiredService<IHttpClientFactory>().CreateClient("CoopApi"));

builder.Services.AddScoped<AuthApiClient>();
builder.Services.AddScoped<DuesApiClient>();
builder.Services.AddScoped<ProfileApiClient>();
builder.Services.AddScoped<TreasurerApiClient>();

await builder.Build().RunAsync();