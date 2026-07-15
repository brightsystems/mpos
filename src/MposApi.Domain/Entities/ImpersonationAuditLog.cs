using MposApi.Domain.Common;

namespace MposApi.Domain.Entities;

public class ImpersonationAuditLog : AuditableEntity
{
    public Guid AdminUserId { get; set; }

    public User AdminUser { get; set; } = null!;

    public Guid TargetUserId { get; set; }

    public User TargetUser { get; set; } = null!;

    public required string Reason { get; set; }

    public DateTime StartedAt { get; set; }

    public DateTime ExpiresAt { get; set; }

    public DateTime? EndedAt { get; set; }

    public string? IpAddress { get; set; }
}
