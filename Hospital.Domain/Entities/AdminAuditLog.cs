namespace Hospital.Domain.Entities;

public sealed class AdminAuditLog
{
    public long Id { get; set; }
    public int ActorUserId { get; set; }
    public string ActorRole { get; set; } = "Admin";
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
    public string? SafeMetadataJson { get; set; }
    public string? IpAddress { get; set; }
}
