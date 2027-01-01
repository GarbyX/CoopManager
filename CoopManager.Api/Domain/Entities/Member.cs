using CoopManager.Shared.Contracts;

namespace CoopManager.Api.Domain.Entities;

public class Member
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public string MembershipNumber { get; set; } = string.Empty; // e.g., COOP-2026-0001
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;
    public bool MustChangePassword { get; set; }
    public DateTimeOffset? PasswordChangedAt { get; set; }

    public MemberRole Role { get; set; } = MemberRole.Member;
    public bool IsActive { get; set; } = true;
    public decimal TotalContributions { get; set; }
    public DateTimeOffset JoinedAt { get; set; } = DateTimeOffset.UtcNow;
    public ProfileAvatarStyle AvatarStyle { get; set; } = ProfileAvatarStyle.Undisclosed;
    public string CurrencyCode { get; set; } = CurrencyCatalog.DefaultCode;

    // Navigation properties
    public ICollection<MonthlyDue> MonthlyDues { get; set; } = [];
    public ICollection<DuesPayment> Payments { get; set; } = [];
}
