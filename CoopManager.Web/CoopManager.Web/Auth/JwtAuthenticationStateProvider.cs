namespace CoopManager.Web.Auth;

using System.Security.Claims;
using System.Text;
using System.Text.Json;
using CoopManager.Web.Client.Auth;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;

public sealed class JwtAuthenticationStateProvider(ProtectedLocalStorage storage)
    : AuthenticationStateProvider, IJwtTokenStore
{
    private const string TokenStorageKey = "coop_jwt_access_token";

    private static readonly ClaimsPrincipal AnonymousPrincipal = new(new ClaimsIdentity());
    private string? _cachedToken;

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        var token = await GetTokenAsync();
        if (string.IsNullOrWhiteSpace(token) || IsExpired(token))
        {
            return new AuthenticationState(AnonymousPrincipal);
        }

        var claims = ParseClaimsFromJwt(token);
        var identity = new ClaimsIdentity(claims, authenticationType: "jwt");
        return new AuthenticationState(new ClaimsPrincipal(identity));
    }

    public async Task<string?> GetTokenAsync()
    {
        if (!string.IsNullOrWhiteSpace(_cachedToken))
        {
            return _cachedToken;
        }

        try
        {
            var result = await storage.GetAsync<string>(TokenStorageKey);
            if (result.Success && !string.IsNullOrWhiteSpace(result.Value))
            {
                _cachedToken = result.Value;
                return _cachedToken;
            }
        }
        catch (InvalidOperationException)
        {
            // ProtectedBrowserStorage is unavailable during static/prerender pass;
            // interactive circuit will re-evaluate GetAuthenticationStateAsync.
        }

        return null;
    }

    public async Task SetTokenAsync(string token)
    {
        _cachedToken = token;
        await storage.SetAsync(TokenStorageKey, token);
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }

    public async Task ClearTokenAsync()
    {
        _cachedToken = null;
        try
        {
            await storage.DeleteAsync(TokenStorageKey);
        }
        catch (InvalidOperationException)
        {
            // Safe ignore if circuit is disposing
        }

        NotifyAuthenticationStateChanged(GetAuthenticationStateChangedTask());
    }

    private Task<AuthenticationState> GetAuthenticationStateChangedTask()
        => Task.FromResult(new AuthenticationState(AnonymousPrincipal));

    private static bool IsExpired(string jwt)
    {
        var claims = ParseClaimsFromJwt(jwt);
        var expClaim = claims.FirstOrDefault(c => c.Type == "exp")?.Value;
        if (!long.TryParse(expClaim, out var unixSeconds))
        {
            return false;
        }

        var expiresAt = DateTimeOffset.FromUnixTimeSeconds(unixSeconds);
        return expiresAt <= DateTimeOffset.UtcNow.AddSeconds(10);
    }

    private static IEnumerable<Claim> ParseClaimsFromJwt(string jwt)
    {
        var parts = jwt.Split('.');
        if (parts.Length != 3)
        {
            return [];
        }

        var payloadJson = Encoding.UTF8.GetString(DecodeBase64Url(parts[1]));
        using var doc = JsonDocument.Parse(payloadJson);

        var claims = new List<Claim>();
        foreach (var prop in doc.RootElement.EnumerateObject())
        {
            if (prop.Value.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in prop.Value.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.String)
                    {
                        claims.Add(new Claim(prop.Name, item.GetString()!));
                    }
                }
            }
            else if (prop.Value.ValueKind is JsonValueKind.String or JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False)
            {
                var value = prop.Value.ToString();
                if (prop.Name is "role" or ClaimTypes.Role)
                {
                    claims.Add(new Claim(ClaimTypes.Role, value));
                }
                else if (prop.Name is "name" or ClaimTypes.Name)
                {
                    claims.Add(new Claim(ClaimTypes.Name, value));
                }
                else if (prop.Name is "sub" or ClaimTypes.NameIdentifier)
                {
                    claims.Add(new Claim(ClaimTypes.NameIdentifier, value));
                }

                claims.Add(new Claim(prop.Name, value));
            }
        }

        return claims;
    }

    private static byte[] DecodeBase64Url(string input)
    {
        var padded = input.Replace('-', '+').Replace('_', '/');
        switch (padded.Length % 4)
        {
            case 2: padded += "=="; break;
            case 3: padded += "="; break;
        }

        return Convert.FromBase64String(padded);
    }
}