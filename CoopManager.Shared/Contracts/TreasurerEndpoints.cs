namespace CoopManager.Shared.Contracts;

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
                          .RequireAuthorization(policy =>
                              policy.RequireRole(nameof(MemberRole.Treasurer), nameof(MemberRole.Admin)))
                          .WithTags("Treasurer");

        group.MapGet("/overview", GetOverviewAsync)
             .Produces<TreasurerOverviewResponse>(StatusCodes.Status200OK)
             .Produces(StatusCodes.Status403Forbidden);

        return group;
    }

    private static async Task<IResult> GetOverviewAsync(
        string? period,
        CoopDbContext db,
        CancellationToken ct)
    {
        var availablePeriods = await db.MonthlyDues
            .AsNoTracking()
            .Select(d => d.BillingPeriod)
            .Distinct()
            .OrderByDescending(p => p)
            .ToListAsync(ct);

        if (availablePeriods.Count == 0)
        {
            return Results.Ok(new TreasurerOverviewResponse(
                SelectedPeriod: period ?? $"{DateTime.UtcNow.Year}-{DateTime.UtcNow.Month:D2}",
                AvailablePeriods: [],
                MonthlySummaries: [],
                MemberDues: []));
        }

        var selectedPeriod = !string.IsNullOrWhiteSpace(period) && availablePeriods.Contains(period)
            ? period
            : availablePeriods[0];

        var summaries = await db.MonthlyDues
            .AsNoTracking()
            .GroupBy(d => d.BillingPeriod)
            .Select(g => new MonthlyCollectionSummaryDto(
                g.Key,
                g.Sum(x => x.AmountDue),
                g.Sum(x => x.AmountPaid),
                g.Sum(x => x.AmountDue - x.AmountPaid),
                g.Count(x => x.Status == DueStatus.Paid),
                g.Count()))
            .OrderByDescending(s => s.BillingPeriod)
            .ToListAsync(ct);

        var memberDues = await db.MonthlyDues
            .AsNoTracking()
            .Where(d => d.BillingPeriod == selectedPeriod)
            .OrderBy(d => d.Member.MembershipNumber)
            .Select(d => new TreasurerMemberDueRowDto(
                d.Id,
                d.MemberId,
                d.Member.MembershipNumber,
                d.Member.FirstName + " " + d.Member.LastName,
                d.Member.Email,
                d.BillingPeriod,
                d.AmountDue,
                d.AmountPaid,
                (DueStatusDto)d.Status,
                d.DueDate,
                d.SettledAt))
            .ToListAsync(ct);

        return Results.Ok(new TreasurerOverviewResponse(
            SelectedPeriod: selectedPeriod,
            AvailablePeriods: availablePeriods,
            MonthlySummaries: summaries,
            MemberDues: memberDues));
    }
}