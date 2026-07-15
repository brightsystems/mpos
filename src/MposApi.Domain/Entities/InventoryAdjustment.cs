using MposApi.Domain.Common;

namespace MposApi.Domain.Entities;

public class InventoryAdjustment : AuditableEntity
{
    public Guid InventoryItemId { get; set; }

    public InventoryItem InventoryItem { get; set; } = null!;

    public decimal QuantityChange { get; set; }

    public decimal QuantityAfter { get; set; }

    public required string Reason { get; set; }
}
