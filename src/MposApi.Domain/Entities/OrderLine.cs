using MposApi.Domain.Common;

namespace MposApi.Domain.Entities;

public class OrderLine : AuditableEntity
{
    public Guid OrderId { get; set; }

    public Order Order { get; set; } = null!;

    public Guid MenuItemId { get; set; }

    public MenuItem MenuItem { get; set; } = null!;

    public required string Name { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal Quantity { get; set; }

    /// <summary>Quantity already settled by completed payments (supports split checks).</summary>
    public decimal PaidQuantity { get; set; }

    public decimal TaxAmount { get; set; }

    public decimal LineTotal { get; set; }

    public ICollection<OrderLineTax> Taxes { get; set; } = [];
}
