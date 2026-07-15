using MposApi.Domain.Common;
using MposApi.Domain.Enums;

namespace MposApi.Domain.Entities;

public class OrganizationMember : AuditableEntity
{
    public Guid OrganizationId { get; set; }

    public Organization Organization { get; set; } = null!;

    public Guid UserId { get; set; }

    public User User { get; set; } = null!;

    public OrganizationRole Role { get; set; }

    public bool IsActive { get; set; } = true;
}
