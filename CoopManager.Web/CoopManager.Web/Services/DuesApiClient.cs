using System.Net.Http.Json;
using CoopManager.Shared.Contracts;

namespace CoopManager.Web.Services;

public sealed class DuesApiClient(HttpClient http)
{
    public async Task<IReadOnlyList<MonthlyDueItemDto>> GetMonthlyDuesAsync(CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<MonthlyDueItemDto>>("api/dues/current-and-upcoming", ct) ?? [];

    public async Task<IReadOnlyList<DuesPaymentHistoryItemDto>> GetPaymentHistoryAsync(CancellationToken ct = default)
        => await http.GetFromJsonAsync<List<DuesPaymentHistoryItemDto>>("api/dues/history", ct) ?? [];

    public async Task<PayMonthlyDueResult> PayDueAsync(PayMonthlyDueRequest request, CancellationToken ct = default)
    {
        var response = await http.PostAsJsonAsync("api/dues/pay", request, ct);
        if (response.IsSuccessStatusCode)
        {
            var receipt = await response.Content.ReadFromJsonAsync<DuesPaymentHistoryItemDto>(cancellationToken: ct);
            return new PayMonthlyDueResult(true, "Payment recorded successfully.", receipt);
        }

        var error = await response.Content.ReadAsStringAsync(ct);
        return new PayMonthlyDueResult(false, string.IsNullOrWhiteSpace(error) ? "Unable to process payment." : error);
    }
}