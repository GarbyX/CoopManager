using System.Net.Http.Json;
using CoopManager.Shared.Contracts;
using CoopManager.Web.Client.Auth;

namespace CoopManager.Web.Client.Services;

public sealed class TreasurerApiClient(HttpClient http, IJwtTokenStore tokenStore)
{
    public async Task<TreasurerOverviewResponse?> GetOverviewAsync(
        string? period = null,
        CancellationToken ct = default)
    {
        var query = string.IsNullOrWhiteSpace(period)
            ? "api/treasurer/overview"
            : $"api/treasurer/overview?period={Uri.EscapeDataString(period)}";

        using var request = new HttpRequestMessage(HttpMethod.Get, query);
        using var response = await http.SendWithJwtAsync(tokenStore, request, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<TreasurerOverviewResponse>(cancellationToken: ct);
    }
}