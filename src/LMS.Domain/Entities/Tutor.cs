namespace LMS.Domain.Entities;

public sealed class Tutor
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string IdentityUserId { get; set; }
    public required string DisplayName { get; set; }
    public DateTimeOffset CreatedUtc { get; set; } = DateTimeOffset.UtcNow;
}
