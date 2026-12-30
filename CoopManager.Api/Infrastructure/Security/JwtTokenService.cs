namespace CoopManager.Api.Infrastructure.Security;

using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using CoopManager.Api.Domain.Entities;
using Microsoft.IdentityModel.Tokens;

// Reads signing configuration from environment variables/configuration (Jwt:Key, Jwt:Issuer, Jwt:Audience) and issues tokens with standard claims (sub, name, email, role, membership_number) matching your JwtAuthenticationStateProvider.

public sealed class JwtTokenService(IConfiguration configuration)
{
    public (string Token, DateTimeOffset ExpiresAt) GenerateToken(Member member)
    {
        var key = configuration["Jwt:Key"]
                  ?? throw new InvalidOperationException("Environment variable 'Jwt__Key' is not configured.");
        var issuer = configuration["Jwt:Issuer"] ?? "CoopManager.Api";
        var audience = configuration["Jwt:Audience"] ?? "CoopManager.Web";

        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        var expiresAt = DateTimeOffset.UtcNow.AddHours(2);
        var fullName = $"{member.FirstName} {member.LastName}".Trim();

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, member.Id.ToString()),
            new(ClaimTypes.NameIdentifier, member.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, member.Email),
            new("name", fullName),
            new(ClaimTypes.Name, fullName),
            new("role", member.Role.ToString()),
            new(ClaimTypes.Role, member.Role.ToString()),
            new("membership_number", member.MembershipNumber)
        };

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: expiresAt.UtcDateTime,
            signingCredentials: credentials);

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }
}