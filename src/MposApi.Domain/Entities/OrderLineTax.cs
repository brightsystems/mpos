using MposApi.Domain.Common;

namespace MposApi.Domain.Entities;

/// <summary>
/// Snapshot of a tax applied to an order line at sale time.
/// </summary>
public class OrderLineTax : AuditableEntity
{
    public Guid OrderLineId { get; set; }

    public OrderLine OrderLine { get; set; } = null!;

    public Guid? TaxDefinitionId { get; set; }

    public required string Name { get; set; }

    public required string Code { get; set; }

    public decimal RatePercent { get; set; }

    public string? MorTaxCode { get; set; }

    public decimal Amount { get; set; }
}
