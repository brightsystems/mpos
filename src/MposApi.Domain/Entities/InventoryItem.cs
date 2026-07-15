using MposApi.Domain.Common;

namespace MposApi.Domain.Entities;

public class InventoryItem : AuditableEntity
{
    public Guid BranchId { get; set; }

    public Branch Branch { get; set; } = null!;

    public Guid MenuItemId { get; set; }

    public MenuItem MenuItem { get; set; } = null!;

    public decimal QuantityOnHand { get; set; }

    public decimal ReservedQty { get; set; }

    public decimal LowStockThreshold { get; set; }
}
