using MposApi.Domain.Common;

namespace MposApi.Domain.Entities;

public class MenuCategory : AuditableEntity
{
    public Guid OrganizationId { get; set; }

    public Organization Organization { get; set; } = null!;

    public Guid? BranchId { get; set; }

    public Branch? Branch { get; set; }

    public required string Name { get; set; }

    public int SortOrder { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<MenuItem> Items { get; set; } = [];
}
