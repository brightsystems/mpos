using MposApi.Domain.Common;

namespace MposApi.Domain.Entities;

public class MenuItemTax : AuditableEntity
{
    public Guid MenuItemId { get; set; }

    public MenuItem MenuItem { get; set; } = null!;

    public Guid TaxDefinitionId { get; set; }

    public TaxDefinition TaxDefinition { get; set; } = null!;
}
