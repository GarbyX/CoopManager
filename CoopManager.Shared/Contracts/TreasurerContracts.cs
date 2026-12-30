namespace CoopManager.Shared.Contracts;

// These endpoints enforce Treasurer / Admin role authorization on both the API and UI, compute monthly collection totals and allow filtering members by billing period, payment status or search term.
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

public sealed record TreasurerOverviewResponse(
    string SelectedPeriod,
    IReadOnlyList<string> AvailablePeriods,
    IReadOnlyList<MonthlyCollectionSummaryDto> MonthlySummaries,
    IReadOnlyList<TreasurerMemberDueRowDto> MemberDues
);