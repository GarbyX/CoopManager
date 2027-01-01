namespace CoopManager.Web.Client.Auth;

using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;

public sealed class WasmJwtAuthenticationStateProvider(IJSRuntime jsRuntime)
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
            var stored = await jsRuntime.InvokeAsync<string?>("localStorage.getItem", TokenStorageKey);
            if (!string.IsNullOrWhiteSpace(stored))
            {
                _cachedToken = stored;
                return _cachedToken;
            }
        }
        catch (JSException)
        {
            // Ignore browser storage errors during restricted contexts.
        }

        return null;
    }

    public async Task SetTokenAsync(string token)
    {
        _cachedToken = token;
        await jsRuntime.InvokeVoidAsync("localStorage.setItem", TokenStorageKey, token);
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }

    public async Task ClearTokenAsync()
    {
        _cachedToken = null;
        try
        {
            await jsRuntime.InvokeVoidAsync("localStorage.removeItem", TokenStorageKey);
        }
        catch (JSException)
        {
            // Safe ignore during teardown.
        }

        NotifyAuthenticationStateChanged(Task.FromResult(new AuthenticationState(AnonymousPrincipal)));
    }

    private static bool IsExpired(string jwt)
    {
        var expClaim = ParseClaimsFromJwt(jwt).FirstOrDefault(c => c.Type == "exp")?.Value;
        if (!long.TryParse(expClaim, out var unixSeconds))
        {
            return false;
        }

        return DateTimeOffset.FromUnixTimeSeconds(unixSeconds) <= DateTimeOffset.UtcNow.AddSeconds(10);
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