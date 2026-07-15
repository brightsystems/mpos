using MposApi.Domain.Common;

namespace MposApi.Domain.Entities;

public class Branch : AuditableEntity
{
    public Guid OrganizationId { get; set; }

    public Organization Organization { get; set; } = null!;

    public required string Name { get; set; }

    public string? Address { get; set; }

    public string? City { get; set; }

    public string? Phone { get; set; }

    public string? Timezone { get; set; }

    public string? Tin { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<BranchMember> Members { get; set; } = [];

    public BranchBankAccount? BankAccount { get; set; }

    public string EffectiveTin => Tin ?? Organization.Tin;
}
