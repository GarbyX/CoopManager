namespace CoopManager.Api.Domain.Entities;

public class DuesPayment
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid MemberId { get; set; }
    public Guid MonthlyDueId { get; set; }

    public string PaymentReference { get; set; } = string.Empty; // Unique gateway/receipt ref
    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; } = PaymentMethod.BankTransfer;
    public string? Notes { get; set; }
    public DateTimeOffset PaidAt { get; set; } = DateTimeOffset.UtcNow;

    // Navigation properties
    public Member Member { get; set; } = null!;
    public MonthlyDue MonthlyDue { get; set; } = null!;
}
