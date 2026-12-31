using System.Reflection;
using System.Text;
using CoopManager.Api.Domain.Entities;
using CoopManager.Api.Endpoints;
using CoopManager.Api.Infrastructure.Persistence; // Verify this matches your CoopDbContext namespace
using CoopManager.Api.Infrastructure.Security;
using CoopManager.Api.Infrastructure.Seeding;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

using CoopManager.Api.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// 1. JWT Authentication & Authorization
var jwtKey = builder.Configuration["Jwt:Key"]
             ?? throw new InvalidOperationException("Environment variable 'Jwt__Key' is not configured.");
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "CoopManager.Api";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "CoopManager.Web";

builder.Services.AddSingleton<JwtTokenService>();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,
            ValidateAudience = true,
            ValidAudience = jwtAudience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(15)
        };
    });

builder.Services.AddAuthorization();

// 2. CORS Policy
builder.Services.AddCors(options =>
{
    options.AddPolicy("BlazorClient", policy =>
    {
        var allowedOrigin = builder.Configuration["Cors:AllowedOrigin"] ?? "https://localhost:7101";
        policy.WithOrigins(allowedOrigin)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

// 3. OpenAPI
builder.Services.AddOpenApi();

// 4. Database & Seeding Services (MUST be registered BEFORE builder.Build())
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
                       ?? throw new InvalidOperationException("Database connection string 'DefaultConnection' is not configured.");

builder.Services.AddDbContext<CoopDbContext>(options =>
    options.UseNpgsql(connectionString, npgsql =>
        npgsql.EnableRetryOnFailure(maxRetryCount: 3)));

builder.Services.AddScoped<IPasswordHasher<Member>, PasswordHasher<Member>>();
builder.Services.AddScoped<CoopDemoSeeder>();

// 5. Build the application ONCE
var app = builder.Build();

// 6. Execute Seeder on Startup (skipped during build-time OpenAPI generation)
if (Assembly.GetEntryAssembly()?.GetName().Name != "GetDocument.Insider" &&
    (app.Environment.IsDevelopment() ||
     string.Equals(Environment.GetEnvironmentVariable("DEMO_SEED_ENABLED"), "true", StringComparison.OrdinalIgnoreCase)))
{
    using var scope = app.Services.CreateScope();
    var seeder = scope.ServiceProvider.GetRequiredService<CoopDemoSeeder>();
    await seeder.SeedAsync();
}

// 7. Configure the HTTP Request Pipeline
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseCors("BlazorClient");
app.UseAuthentication();
app.UseAuthorization();

app.MapAuthEndpoints();
app.MapDuesEndpoints();

app.Run();
