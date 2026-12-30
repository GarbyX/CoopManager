using CoopManager.Web.Client.Pages;
using CoopManager.Web.Components;
using CoopManager.Web.Services;

// 1. Create the builder FIRST
var builder = WebApplication.CreateBuilder(args);

// 2. Now you can use 'builder' to read config and register services
var apiBaseUrl = builder.Configuration["ApiSettings:BaseUrl"] 
                 ?? throw new InvalidOperationException("ApiSettings:BaseUrl is not configured.");

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(apiBaseUrl) });
builder.Services.AddScoped<DuesApiClient>();
builder.Services.AddScoped<AuthApiClient>();

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddInteractiveWebAssemblyComponents();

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
// 