using MposApi.Domain.Common;

namespace MposApi.Domain.Entities;

public class BranchBankAccount : AuditableEntity
{
    public Guid BranchId { get; set; }

    public Branch Branch { get; set; } = null!;

    public required string BankName { get; set; }

    public required string AccountNumber { get; set; }

    public required string AccountHolderName { get; set; }

    public string? BranchCode { get; set; }
}
