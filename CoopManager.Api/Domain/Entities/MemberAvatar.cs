namespace CoopManager.Api.Domain.Entities;

public sealed class MemberAvatar
{
    public Guid MemberId { get; set; }
    public byte[] ImageData { get; set; } = [];
    public string ContentType { get; set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
