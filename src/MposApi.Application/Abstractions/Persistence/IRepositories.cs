using MposApi.Domain.Entities;

namespace MposApi.Application.Abstractions.Persistence;

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<User?> GetByPhoneAsync(string phone, CancellationToken cancellationToken = default);

    Task<User> CreateAsync(User user, CancellationToken cancellationToken = default);
}

public interface IRefreshTokenRepository
{
    Task<RefreshToken?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<RefreshToken?> GetActiveByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RefreshToken>> GetActiveByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    Task AddAsync(RefreshToken token, CancellationToken cancellationToken = default);

    Task RevokeAllForUserAsync(Guid userId, CancellationToken cancellationToken = default);
}

public interface IOrganizationRepository
{
    Task<Organization?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Organization>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    Task AddAsync(Organization organization, CancellationToken cancellationToken = default);

    Task<bool> UserHasAccessAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default);

    Task<bool> UserHasReadAccessAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default);
}

public interface IBranchRepository
{
    Task<Branch?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Branch>> GetByOrganizationIdAsync(Guid organizationId, CancellationToken cancellationToken = default);

    Task AddAsync(Branch branch, CancellationToken cancellationToken = default);

    Task<bool> UserHasAccessAsync(Guid userId, Guid branchId, CancellationToken cancellationToken = default);
}

public interface IMembershipRepository
{
    Task AddOrganizationMemberAsync(OrganizationMember member, CancellationToken cancellationToken = default);

    Task AddBranchMemberAsync(BranchMember member, CancellationToken cancellationToken = default);

    Task<OrganizationMember?> GetOrganizationMemberAsync(Guid organizationId, Guid userId, CancellationToken cancellationToken = default);

    Task<BranchMember?> GetBranchMemberAsync(Guid branchId, Guid userId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BranchMember>> GetBranchMembersAsync(Guid branchId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MembershipSummary>> GetMembershipSummariesAsync(Guid userId, CancellationToken cancellationToken = default);
}

public sealed record MembershipSummary(
    Guid OrganizationId,
    string OrganizationName,
    string? OrganizationRole,
    Guid? BranchId,
    string? BranchName,
    string? BranchRole);

public interface IImpersonationAuditRepository
{
    Task AddAsync(ImpersonationAuditLog log, CancellationToken cancellationToken = default);
}
