using MposApi.Domain.Common;
using MposApi.Domain.Enums;

namespace MposApi.Domain.Entities;

public class Order : AuditableEntity
{
    public Guid OrganizationId { get; set; }

    public Organization Organization { get; set; } = null!;

    public Guid BranchId { get; set; }

    public Branch Branch { get; set; } = null!;

    public required string OrderNumber { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.Draft;

    public string? CustomerPhone { get; set; }

    public string? CustomerName { get; set; }

    public string? CustomerTin { get; set; }

    public decimal Subtotal { get; set; }

    public decimal TaxAmount { get; set; }

    public decimal TotalAmount { get; set; }

    public string? ClientOrderId { get; set; }

    public string? TableNumber { get; set; }

    public string? TicketNumber { get; set; }

    public ICollection<OrderLine> Lines { get; set; } = [];

    public ICollection<Payment> Payments { get; set; } = [];

    public FiscalInvoice? FiscalInvoice { get; set; }
}
