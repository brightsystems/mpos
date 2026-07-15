namespace MposApi.Application.Abstractions;

public interface ITenantContext
{
    Guid? OrganizationId { get; }

    Guid? BranchId { get; }

    bool HasOrganization { get; }

    bool HasBranch { get; }
}

public interface ICurrentUser
{
    Guid UserId { get; }

    string? SessionId { get; }

    bool IsPlatformAdmin { get; }

    bool IsImpersonating { get; }

    Guid? ImpersonatorId { get; }

    IReadOnlyList<string> Roles { get; }

    IReadOnlyList<string> Permissions { get; }
}
