namespace CoopManager.Api.Endpoints;

using CoopManager.Api.Domain;
using CoopManager.Api.Infrastructure;
using CoopManager.Shared.Contracts;
using Microsoft.EntityFrameworkCore;

// Backend Treasurer Endpoints (CoopManager.Api/Endpoints/TreasurerEndpoints.cs)
// GET /api/treasurer/overview?period=2026-12: Protected with .RequireAuthorization(...) restricting access to Treasurer and Admin roles.
// Aggregates monthly expected vs. collected totals across all billing periods and returns every member's due status for the selected period.


public static class TreasurerEndpoints
{
    public static RouteGroupBuilder MapTreasurerEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/treasurer")
            .WithTags("Treasurer")
            .RequireAuthorization(policy => policy.RequireRole(
                nameof(MemberRole.Treasurer),
                nameof(MemberRole.Admin)));

        group.MapGet("/overview", GetOverviewAsync)
             .Produces<TreasurerOverviewResponse>();

        return group;
    }

    private static async Task<IResult> GetOverviewAsync(
        CoopDbContext db,
        string? period,
        CancellationToken ct)
    {
        var dues = await db.MonthlyDues
            .AsNoTracking()
            .Include(d => d.Member)
            .Include(d => d.Payments)
            .ToListAsync(ct);

        var availablePeriods = dues
            .Select(d => d.BillingPeriod)
            .Distinct(StringComparer.Ordinal)
            .OrderDescending(StringComparer.Ordinal)
            .ToList();

        var selectedPeriod = !string.IsNullOrWhiteSpace(period) &&
                             availablePeriods.Contains(period, StringComparer.Ordinal)
            ? period
            : availablePeriods.FirstOrDefault() ?? string.Empty;

        var monthlySummaries = dues
            .GroupBy(d => d.BillingPeriod, StringComparer.Ordinal)
            .OrderByDescending(g => g.Key, StringComparer.Ordinal)
            .Select(g =>
            {
                var expected = g.Sum(d => d.AmountDue);
                var collected = g.Sum(d => d.Payments.Sum(p => p.Amount));
                var outstanding = Math.Max(0m, expected - collected);
                var totalMembers = g.Count();
                var paidMembers = g.Count(d => d.Payments.Sum(p => p.Amount) >= d.AmountDue);

                // 6 positional args — CollectionRatePercent is computed on the DTO
                return new MonthlyCollectionSummaryDto(
                    g.Key,
                    expected,
                    collected,
                    outstanding,
                    paidMembers,
                    totalMembers);
            })
            .ToList();

        var memberDues = dues
            .Where(d => string.Equals(d.BillingPeriod, selectedPeriod, StringComparison.Ordinal))
            .OrderBy(d => d.Member.FirstName, StringComparer.OrdinalIgnoreCase)
            .Select(d =>
            {
                var amountPaid = d.Payments.Sum(p => p.Amount);
                var status = MapStatus(d.Status);
                DateTimeOffset? settledAt = amountPaid >= d.AmountDue && d.Payments.Count > 0
                    ? d.Payments.Max(p => p.PaidAt)
                    : null;

                // 11 positional args — BalanceRemaining is computed on the DTO
                return new TreasurerMemberDueRowDto(
                    d.Id,
                    d.MemberId,
                    d.Member.MembershipNumber,
                    d.Member.FirstName,
                    d.Member.Email,
                    d.BillingPeriod,
                    d.AmountDue,
                    amountPaid,
                    status,
                    d.DueDate,
                    settledAt);
            })
            .ToList();

        // 4 positional args
        var response = new TreasurerOverviewResponse(
            selectedPeriod,
            availablePeriods,
            monthlySummaries,
            memberDues);

        return Results.Ok(response);
    }

    private static DueStatusDto MapStatus(DueStatus status) => status switch
    {
        DueStatus.Paid => DueStatusDto.Paid,
        DueStatus.PartiallyPaid => DueStatusDto.PartiallyPaid,
        DueStatus.Overdue => DueStatusDto.Overdue,
        _ => DueStatusDto.Pending
    };
}