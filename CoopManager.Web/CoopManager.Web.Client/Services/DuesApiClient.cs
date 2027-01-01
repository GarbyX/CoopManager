using System.Net.Http.Json;
using CoopManager.Shared.Contracts;
using CoopManager.Web.Client.Auth;

namespace CoopManager.Web.Client.Services;

public sealed class DuesApiClient(HttpClient http, IJwtTokenStore tokenStore)
{
    public async Task<IReadOnlyList<MonthlyDueItemDto>> GetMonthlyDuesAsync(CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/dues/current-and-upcoming");
        using var response = await http.SendWithJwtAsync(tokenStore, request, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<MonthlyDueItemDto>>(cancellationToken: ct) ?? [];
    }

    public async Task<IReadOnlyList<DuesPaymentHistoryItemDto>> GetPaymentHistoryAsync(CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/dues/history");
        using var response = await http.SendWithJwtAsync(tokenStore, request, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<DuesPaymentHistoryItemDto>>(cancellationToken: ct) ?? [];
    }

    public async Task<PayMonthlyDueResult> PayDueAsync(PayMonthlyDueRequest request, CancellationToken ct = default)
    {
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "api/dues/pay")
        {
            Content = JsonContent.Create(request)
        };
        using var response = await http.SendWithJwtAsync(tokenStore, httpRequest, ct);
        if (response.IsSuccessStatusCode)
        {
            var receipt = await response.Content.ReadFromJsonAsync<DuesPaymentHistoryItemDto>(cancellationToken: ct);
            return new PayMonthlyDueResult(true, "Payment recorded successfully.", receipt);
        }

        var error = await response.Content.ReadAsStringAsync(ct);
        return new PayMonthlyDueResult(false, string.IsNullOrWhiteSpace(error) ? "Unable to process payment." : error);
    }
}