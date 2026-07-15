using MposApi.Domain.Common;

namespace MposApi.Domain.Entities;

public class OrganizationBankAccount : AuditableEntity
{
    public Guid OrganizationId { get; set; }

    public Organization Organization { get; set; } = null!;

    public required string BankName { get; set; }

    public required string AccountNumber { get; set; }

    public required string AccountHolderName { get; set; }

    public string? BranchCode { get; set; }
}
