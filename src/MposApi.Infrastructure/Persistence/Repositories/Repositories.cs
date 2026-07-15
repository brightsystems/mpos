using MposApi.Application.Abstractions.Persistence;
using MposApi.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace MposApi.Infrastructure.Persistence.Repositories;

public sealed class UnitOfWork(AppDbContext dbContext) : IUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);
}

public sealed class UserRepository(AppDbContext dbContext) : IUserRepository
{
    public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Users.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<User?> GetByPhoneAsync(string phone, CancellationToken cancellationToken = default) =>
        dbContext.Users.FirstOrDefaultAsync(x => x.Phone == phone, cancellationToken);

    public async Task<User> CreateAsync(User user, CancellationToken cancellationToken = default)
    {
        dbContext.Users.Add(user);

        return user;
    }
}

public sealed class RefreshTokenRepository(AppDbContext dbContext) : IRefreshTokenRepository
{
    public Task<RefreshToken?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.RefreshTokens.Include(x => x.User).FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<RefreshToken?> GetActiveByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default) =>
        dbContext.RefreshTokens
            .Include(x => x.User)
            .FirstOrDefaultAsync(x => x.TokenHash == tokenHash && x.RevokedAt == null, cancellationToken);

    public async Task<IReadOnlyList<RefreshToken>> GetActiveByUserIdAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await dbContext.RefreshTokens
            .Where(x => x.UserId == userId && x.RevokedAt == null && x.ExpiresAt > DateTime.UtcNow)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(RefreshToken token, CancellationToken cancellationToken = default) =>
        dbContext.RefreshTokens.Add(token);

    public async Task RevokeAllForUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var tokens = await dbContext.RefreshTokens
            .Where(x => x.UserId == userId && x.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var token in tokens)
        {
            token.RevokedAt = DateTime.UtcNow;
            token.UpdatedAt = DateTime.UtcNow;
        }
    }
}

public sealed class OrganizationRepository(AppDbContext dbContext) : IOrganizationRepository
{
    public Task<Organization?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Organizations
            .Include(x => x.BankAccount)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Organization>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var orgIdsFromMembership = await dbContext.OrganizationMembers
            .Where(x => x.UserId == userId && x.IsActive)
            .Select(x => x.OrganizationId)
            .ToListAsync(cancellationToken);

        var orgIdsFromBranches = await dbContext.BranchMembers
            .Where(x => x.UserId == userId && x.IsActive)
            .Select(x => x.Branch.OrganizationId)
            .Distinct()
            .ToListAsync(cancellationToken);

        var organizationIds = orgIdsFromMembership.Union(orgIdsFromBranches).ToList();

        return await dbContext.Organizations
            .Where(x => organizationIds.Contains(x.Id))
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Organization organization, CancellationToken cancellationToken = default) =>
        dbContext.Organizations.Add(organization);

    public Task<bool> UserHasAccessAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default) =>
        dbContext.OrganizationMembers.AnyAsync(
            x => x.OrganizationId == organizationId && x.UserId == userId && x.IsActive,
            cancellationToken);

    public async Task<bool> UserHasReadAccessAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default)
    {
        if (await UserHasAccessAsync(userId, organizationId, cancellationToken))
        {
            return true;
        }

        return await dbContext.BranchMembers.AnyAsync(
            x => x.UserId == userId && x.IsActive && x.Branch.OrganizationId == organizationId,
            cancellationToken);
    }
}

public sealed class BranchRepository(AppDbContext dbContext) : IBranchRepository
{
    public Task<Branch?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Branches
            .Include(x => x.Organization)
            .Include(x => x.BankAccount)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Branch>> GetByOrganizationIdAsync(Guid organizationId, CancellationToken cancellationToken = default) =>
        await dbContext.Branches
            .Include(x => x.Organization)
            .Where(x => x.OrganizationId == organizationId)
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(Branch branch, CancellationToken cancellationToken = default) =>
        dbContext.Branches.Add(branch);

    public async Task<bool> UserHasAccessAsync(Guid userId, Guid branchId, CancellationToken cancellationToken = default)
    {
        var branch = await dbContext.Branches.AsNoTracking().FirstOrDefaultAsync(x => x.Id == branchId, cancellationToken);

        if (branch is null)
        {
            return false;
        }

        var hasBranchAccess = await dbContext.BranchMembers.AnyAsync(
            x => x.BranchId == branchId && x.UserId == userId && x.IsActive,
            cancellationToken);

        if (hasBranchAccess)
        {
            return true;
        }

        return await dbContext.OrganizationMembers.AnyAsync(
            x => x.OrganizationId == branch.OrganizationId && x.UserId == userId && x.IsActive,
            cancellationToken);
    }
}

public sealed class MembershipRepository(AppDbContext dbContext) : IMembershipRepository
{
    public async Task AddOrganizationMemberAsync(OrganizationMember member, CancellationToken cancellationToken = default) =>
        dbContext.OrganizationMembers.Add(member);

    public async Task AddBranchMemberAsync(BranchMember member, CancellationToken cancellationToken = default) =>
        dbContext.BranchMembers.Add(member);

    public Task<OrganizationMember?> GetOrganizationMemberAsync(Guid organizationId, Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.OrganizationMembers.FirstOrDefaultAsync(
            x => x.OrganizationId == organizationId && x.UserId == userId && x.IsActive,
            cancellationToken);

    public Task<BranchMember?> GetBranchMemberAsync(Guid branchId, Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.BranchMembers
            .Include(x => x.User)
            .Include(x => x.Branch)
            .ThenInclude(x => x.Organization)
            .FirstOrDefaultAsync(
            x => x.BranchId == branchId && x.UserId == userId && x.IsActive,
            cancellationToken);

    public async Task<IReadOnlyList<BranchMember>> GetBranchMembersAsync(Guid branchId, CancellationToken cancellationToken = default) =>
        await dbContext.BranchMembers
            .Include(x => x.User)
            .Where(x => x.BranchId == branchId && x.IsActive)
            .OrderBy(x => x.User.FullName)
            .ThenBy(x => x.User.Phone)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<MembershipSummary>> GetMembershipSummariesAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var orgMemberships = await dbContext.OrganizationMembers
            .Include(x => x.Organization)
            .Where(x => x.UserId == userId && x.IsActive)
            .ToListAsync(cancellationToken);

        var branchMemberships = await dbContext.BranchMembers
            .Include(x => x.Branch)
            .ThenInclude(x => x.Organization)
            .Where(x => x.UserId == userId && x.IsActive)
            .ToListAsync(cancellationToken);

        var summaries = new List<MembershipSummary>();

        foreach (var org in orgMemberships)
        {
            summaries.Add(new MembershipSummary(
                org.OrganizationId,
                org.Organization.Name,
                org.Role.ToString(),
                null,
                null,
                null));
        }

        foreach (var branch in branchMemberships)
        {
            summaries.Add(new MembershipSummary(
                branch.Branch.OrganizationId,
                branch.Branch.Organization.Name,
                null,
                branch.BranchId,
                branch.Branch.Name,
                branch.Role.ToString()));
        }

        return summaries;
    }
}

public sealed class ImpersonationAuditRepository(AppDbContext dbContext) : IImpersonationAuditRepository
{
    public async Task AddAsync(ImpersonationAuditLog log, CancellationToken cancellationToken = default) =>
        dbContext.ImpersonationAuditLogs.Add(log);
}
