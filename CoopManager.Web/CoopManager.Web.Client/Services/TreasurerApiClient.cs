using System.Net.Http.Json;
using CoopManager.Shared.Contracts;

namespace CoopManager.Web.Client.Services;

public sealed class TreasurerApiClient(HttpClient http)
{
    public async Task<TreasurerOverviewResponse?> GetOverviewAsync(
        string? period = null,
        CancellationToken ct = default)
    {
        var query = string.IsNullOrWhiteSpace(period)
            ? "api/treasurer/overview"
            : $"api/treasurer/overview?period={Uri.EscapeDataString(period)}";

        return await http.GetFromJsonAsync<TreasurerOverviewResponse>(query, ct);
    }
}