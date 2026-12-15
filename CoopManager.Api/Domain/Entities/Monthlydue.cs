namespace CoopManager.Api.Domain.Entities;

public class MonthlyDue
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid MemberId { get; set; }

    /// <summary>
    /// Billing period in YYYY-MM format (e.g., "2026-12").
    /// </summary>
    public string BillingPeriod { get; set; } = string.Empty;
    public decimal AmountDue { get; set; }
    public decimal AmountPaid { get; set; }
    public DueStatus Status { get; set; } = DueStatus.Pending;

    public DateOnly DueDate { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? SettledAt { get; set; }

    // Optimistic concurrency token for concurrent payment protection
    public uint RowVersion { get; set; }

    // Navigation properties
    public Member Member { get; set; } = null!;
    public ICollection<DuesPayment> Payments { get; set; } = [];
}
