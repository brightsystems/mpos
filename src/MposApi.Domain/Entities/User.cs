using MposApi.Domain.Common;

namespace MposApi.Domain.Entities;

public class User : AuditableEntity
{
    public required string Phone { get; set; }

    public string? Email { get; set; }

    public string? FullName { get; set; }

    public bool IsPlatformAdmin { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<RefreshToken> RefreshTokens { get; set; } = [];

    public ICollection<OrganizationMember> OrganizationMemberships { get; set; } = [];

    public ICollection<BranchMember> BranchMemberships { get; set; } = [];
}
