using CoopManager.Web.Client.Auth;
using CoopManager.Web.Client.Services;
using CoopManager.Web.Services;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

// 1. Read the API URL from wwwroot/appsettings.json
var apiBaseUrl = builder.Configuration["ApiSettings:BaseUrl"]
                 ?? throw new InvalidOperationException("ApiSettings:BaseUrl is not configured.");

// 2. Register WebAssembly auth state and bearer token handler
builder.Services.AddAuthorizationCore();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<WasmJwtAuthenticationStateProvider>();
builder.Services.AddScoped<IJwtTokenStore>(sp =>
    sp.GetRequiredService<WasmJwtAuthenticationStateProvider>());
builder.Services.AddScoped<AuthenticationStateProvider>(sp =>
    sp.GetRequiredService<WasmJwtAuthenticationStateProvider>());
builder.Services.AddTransient<WasmJwtAuthorizationMessageHandler>();

// 3. Register named HttpClient with automatic Bearer injection
builder.Services.AddHttpClient("CoopApi", client =>
    {
        client.BaseAddress = new Uri(apiBaseUrl);
    })
    .AddHttpMessageHandler<WasmJwtAuthorizationMessageHandler>();

builder.Services.AddScoped(sp =>
    sp.GetRequiredService<IHttpClientFactory>().CreateClient("CoopApi"));

// 4. Register shared API clients
builder.Services.AddScoped<AuthApiClient>();
builder.Services.AddScoped<DuesApiClient>();
builder.Services.AddScoped<TreasurerApiClient>();

await builder.Build().RunAsync();