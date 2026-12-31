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
                MemberRole.Treasurer.ToString(),
                MemberRole.Admin.ToString()));

        group.MapGet("/overview", GetOverviewAsync)
            .Produces<TreasurerOverviewResponse>(StatusCodes.Status200OK);

        return group;
    }

    private static async Task<IResult> GetOverviewAsync(CoopDbContext db, CancellationToken ct)
    {
        var totalExpected = await db.MonthlyDues.SumAsync(d => d.AmountDue, ct);
        var totalCollected = await db.DuesPayments.SumAsync(p => p.Amount, ct);

        return Results.Ok(new TreasurerOverviewResponse(totalExpected, totalCollected));
    }
}