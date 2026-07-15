using MposApi.Domain.Common;

namespace MposApi.Domain.Entities;

public class TaxDefinition : AuditableEntity
{
    public Guid OrganizationId { get; set; }

    public Organization Organization { get; set; } = null!;

    public required string Name { get; set; }

    public required string Code { get; set; }

    public decimal RatePercent { get; set; }

    /// <summary>
    /// When set, this tax is reported to MoR on fiscal lines. At most one fiscal tax may be assigned per product.
    /// </summary>
    public string? MorTaxCode { get; set; }

    public bool IsActive { get; set; } = true;

    public int SortOrder { get; set; }

    public ICollection<MenuItemTax> MenuItemTaxes { get; set; } = [];
}
