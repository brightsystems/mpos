using MposApi.Domain.Common;

namespace MposApi.Domain.Entities;

public class BranchMenuOverride : AuditableEntity
{
    public Guid BranchId { get; set; }

    public Branch Branch { get; set; } = null!;

    public Guid MenuItemId { get; set; }

    public MenuItem MenuItem { get; set; } = null!;

    public decimal? PriceOverride { get; set; }

    public bool? IsAvailable { get; set; }

    public int? SortOrderOverride { get; set; }
}
