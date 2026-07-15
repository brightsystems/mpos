using MposApi.Domain.Common;
using MposApi.Domain.Enums;

namespace MposApi.Domain.Entities;

public class Organization : AuditableEntity
{
    public required string Name { get; set; }

    public OrganizationType Type { get; set; }

    public required string Tin { get; set; }

    public SettlementLevel SettlementLevel { get; set; } = SettlementLevel.Organization;

    public decimal PlatformFeePercent { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<Branch> Branches { get; set; } = [];

    public ICollection<OrganizationMember> Members { get; set; } = [];

    public OrganizationBankAccount? BankAccount { get; set; }

    public OrganizationMorSettings? MorSettings { get; set; }

    public OrganizationPaymentSettings? PaymentSettings { get; set; }

    public ICollection<TaxDefinition> TaxDefinitions { get; set; } = [];
}
