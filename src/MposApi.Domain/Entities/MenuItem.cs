using MposApi.Domain.Common;

namespace MposApi.Domain.Entities;

public class MenuItem : AuditableEntity
{
    public Guid OrganizationId { get; set; }

    public Organization Organization { get; set; } = null!;

    public Guid? BranchId { get; set; }

    public Branch? Branch { get; set; }

    public Guid CategoryId { get; set; }

    public MenuCategory Category { get; set; } = null!;

    public required string Name { get; set; }

    public string? Description { get; set; }

    public decimal Price { get; set; }

    public string? Sku { get; set; }

    public string? ImageUrl { get; set; }

    public bool TrackInventory { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<BranchMenuOverride> BranchOverrides { get; set; } = [];

    public ICollection<MenuItemTax> Taxes { get; set; } = [];
}
