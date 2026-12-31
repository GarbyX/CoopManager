using CoopManager.Web.Auth;
using CoopManager.Web.Services;
using CoopManager.Web.Client.Pages;
using CoopManager.Web.Components;
using Microsoft.AspNetCore.Components.Authorization;
using CoopManager.Web.Client.Services;

// 1. Create the builder FIRST
var builder = WebApplication.CreateBuilder(args);

// 2. Now you can use 'builder' to read config and register services
var apiBaseUrl = builder.Configuration["ApiSettings:BaseUrl"] 
                 ?? throw new InvalidOperationException("ApiSettings:BaseUrl is not configured.");

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(apiBaseUrl) });
builder.Services.AddScoped<DuesApiClient>();
builder.Services.AddScoped<AuthApiClient>();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<JwtAuthenticationStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<JwtAuthenticationStateProvider>());
builder.Services.AddTransient<JwtAuthorizationMessageHandler>();

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddInteractiveWebAssemblyComponents();

builder.Services.AddHttpClient("CoopApi", client =>
    {
        client.BaseAddress = new Uri(apiBaseUrl);
    })
    .AddHttpMessageHandler<JwtAuthorizationMessageHandler>();

builder.Services.AddScoped(sp => sp.GetRequiredService<IHttpClientFactory>().CreateClient("CoopApi"));
builder.Services.AddScoped<AuthApiClient>();
builder.Services.AddScoped<DuesApiClient>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseWebAssemblyDebugging();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();
app.UseAntiforgery();
app.MapStaticAssets();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(CoopManager.Web.Client._Imports).Assembly);

app.Run();

// Notice that this app uses .AddInteractiveWebAssemblyComponents().
// Since I am registering DuesApiClient, AuthApiClient and HttpClient in the Server project's Program.cs, components that render on the client
// (WebAssembly) won't automatically have access to them unless registered in CoopManager.Web.Client project's Program.cs.

// Wrap your root Router in <CascadingAuthenticationState> if you do not use AddCascadingAuthenticationState() and
// use <AuthorizeView> in your nav bar to show the member's name and Sign Out action when authenticated.)