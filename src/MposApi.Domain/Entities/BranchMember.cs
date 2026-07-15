using MposApi.Domain.Common;
using MposApi.Domain.Enums;

namespace MposApi.Domain.Entities;

public class BranchMember : AuditableEntity
{
    public Guid BranchId { get; set; }

    public Branch Branch { get; set; } = null!;

    public Guid UserId { get; set; }

    public User User { get; set; } = null!;

    public BranchRole Role { get; set; }

    public bool IsActive { get; set; } = true;
}
