namespace CoopManager.Shared.Contracts;

public enum DueStatusDto
{
    Pending = 1,
    PartiallyPaid = 2,
    Paid = 3,
    Overdue = 4
}

public enum PaymentMethodDto
{
    BankTransfer = 1,
    Card = 2,
    Ussd = 3,
    Cash = 4
}

public sealed record MonthlyDueItemDto(
    Guid Id,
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

public sealed record DuesPaymentHistoryItemDto(
    Guid Id,
    Guid MonthlyDueId,
    string BillingPeriod,
    string PaymentReference,
    decimal Amount,
    PaymentMethodDto Method,
    string? Notes,
    DateTimeOffset PaidAt
);

public sealed record PayMonthlyDueRequest(
    Guid MonthlyDueId,
    decimal Amount,
    PaymentMethodDto Method,
    string? Notes
);

public sealed record PayMonthlyDueResult(
    bool Success,
    string Message,
    DuesPaymentHistoryItemDto? Receipt = null
);