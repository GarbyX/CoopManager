using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using CoopManager.Web.Services; // Make sure this namespace is accessible to the Client project

// var builder = WebAssemblyHostBuilder.CreateDefault(args);
// await builder.Build().RunAsync();


 // In CoopManager.Web.Client/Program.cs, you need to register the exact same HttpClient and API services so your pages don't crash when Blazor switches from Server rendering to WebAssembly (Client) rendering.
 // Right now, the client project has no idea what DuesApiClient or AuthApiClient are.
 
 var builder = WebAssemblyHostBuilder.CreateDefault(args);

// 1. Read the API URL from the Client's wwwroot/appsettings.json
 var apiBaseUrl = builder.Configuration["ApiSettings:BaseUrl"] 
                  ?? throw new InvalidOperationException("ApiSettings:BaseUrl is not configured.");

// 2. Register HttpClient and your API clients for WebAssembly
 builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(apiBaseUrl) });
 builder.Services.AddScoped<DuesApiClient>();
 builder.Services.AddScoped<AuthApiClient>();

 await builder.Build().RunAsync();