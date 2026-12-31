using System.Net.Http.Json;
using CoopManager.Shared.Contracts;

namespace CoopManager.Web.Client.Services;

public sealed class TreasurerApiClient(HttpClient http)
{
    public async Task<TreasurerOverviewResponse?> GetOverviewAsync(CancellationToken ct = default)
        => await http.GetFromJsonAsync<TreasurerOverviewResponse>("api/treasurer/overview", ct);
}