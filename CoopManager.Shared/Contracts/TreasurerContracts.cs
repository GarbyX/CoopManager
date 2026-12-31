namespace CoopManager.Shared.Contracts;

// These endpoints enforce Treasurer / Admin role authorization on both the API and UI, compute monthly collection totals and allow filtering members by billing period, payment status or search term.

/// <summary>
/// Monthly dues collection summary for a single billing cycle.
/// Used by Treasurer/Admin overview endpoints and UI.
/// </summary>
public sealed record MonthlyCollectionSummaryDto(
    string BillingPeriod,
    decimal ExpectedAmount,
    decimal CollectedAmount,
    decimal OutstandingAmount,
    int PaidMembersCount,
    int TotalMembersCount
)
{
    public decimal CollectionRatePercent => ExpectedAmount <= 0m
        ? 0m
        : Math.Round((CollectedAmount / ExpectedAmount) * 100m, 1);
}

/// <summary>
/// Member dues row for the selected billing period, supporting status and search filtering.
/// </summary>
public sealed record TreasurerMemberDueRowDto(
    Guid DueId,
    Guid MemberId,
    string MembershipNumber,
    string FullName,
    string Email,
    string BillingPeriod,
    decimal AmountDue,
    decimal AmountPaid,
    DueStatusDto Status,
    DateOnly DueDate,
    DateTimeOffset? SettledAt
)
{
    public decimal BalanceRemaining => Math.Max(0m, AmountDue - AmountPaid);
}

/// <summary>
/// Aggregated payload returned by <c>GET /api/treasurer/overview</c>.
/// </summary>
public sealed record TreasurerOverviewResponse(
    string SelectedPeriod,
    IReadOnlyList<string> AvailablePeriods,
    IReadOnlyList<MonthlyCollectionSummaryDto> MonthlySummaries,
    IReadOnlyList<TreasurerMemberDueRowDto> MemberDues
);