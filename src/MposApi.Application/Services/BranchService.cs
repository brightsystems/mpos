using MposApi.Application.Abstractions;
using MposApi.Application.Abstractions.Persistence;
using MposApi.Application.Common;
using MposApi.Contracts.Branches;
using MposApi.Contracts.Organizations;
using MposApi.Domain.Entities;
using MposApi.Domain.Enums;

namespace MposApi.Application.Services;

public sealed class BranchService(
    IOrganizationRepository organizationRepository,
    IBranchRepository branchRepository,
    IMembershipRepository membershipRepository,
    IUnitOfWork unitOfWork) : IBranchService
{
    public async Task<Result<BranchResponse>> CreateAsync(Guid userId, Guid organizationId, CreateBranchRequest request, CancellationToken cancellationToken = default)
    {
        var member = await membershipRepository.GetOrganizationMemberAsync(organizationId, userId, cancellationToken);

        if (member is null || member.Role is not (OrganizationRole.Owner or OrganizationRole.OrgAdmin))
        {
            return Result<BranchResponse>.Failure("Insufficient permissions.");
        }

        var organization = await organizationRepository.GetByIdAsync(organizationId, cancellationToken);

        if (organization is null)
        {
            return Result<BranchResponse>.Failure("Organization not found.");
        }

        var branch = new Branch
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            Organization = organization,
            Name = request.Name.Trim(),
            Address = request.Address?.Trim(),
            City = request.City?.Trim(),
            Phone = request.Phone is null ? null : PhoneNormalizer.Normalize(request.Phone),
            Timezone = request.Timezone?.Trim(),
            Tin = request.Tin?.Trim(),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            CreatedById = userId,
        };

        await branchRepository.AddAsync(branch, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<BranchResponse>.Success(Map(branch));
    }

    public async Task<Result<BranchResponse>> GetByIdAsync(Guid userId, Guid branchId, CancellationToken cancellationToken = default)
    {
        if (!await branchRepository.UserHasAccessAsync(userId, branchId, cancellationToken))
        {
            return Result<BranchResponse>.Failure("Branch not found or access denied.");
        }

        var branch = await branchRepository.GetByIdAsync(branchId, cancellationToken);

        if (branch is null)
        {
            return Result<BranchResponse>.Failure("Branch not found.");
        }

        return Result<BranchResponse>.Success(Map(branch));
    }

    public async Task<Result<IReadOnlyList<BranchResponse>>> GetByOrganizationAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default)
    {
        if (!await organizationRepository.UserHasReadAccessAsync(userId, organizationId, cancellationToken))
        {
            return Result<IReadOnlyList<BranchResponse>>.Failure("Organization not found or access denied.");
        }

        var branches = await branchRepository.GetByOrganizationIdAsync(organizationId, cancellationToken);

        return Result<IReadOnlyList<BranchResponse>>.Success(branches.Select(Map).ToList());
    }

    public async Task<Result<BranchResponse>> UpdateAsync(Guid userId, Guid branchId, UpdateBranchRequest request, CancellationToken cancellationToken = default)
    {
        var branch = await branchRepository.GetByIdAsync(branchId, cancellationToken);

        if (branch is null)
        {
            return Result<BranchResponse>.Failure("Branch not found.");
        }

        var branchMember = await membershipRepository.GetBranchMemberAsync(branchId, userId, cancellationToken);
        var orgMember = await membershipRepository.GetOrganizationMemberAsync(branch.OrganizationId, userId, cancellationToken);

        var canManage = branchMember?.Role == BranchRole.BranchManager
            || orgMember?.Role is OrganizationRole.Owner or OrganizationRole.OrgAdmin;

        if (!canManage)
        {
            return Result<BranchResponse>.Failure("Insufficient permissions.");
        }

        branch.Name = request.Name.Trim();
        branch.Address = request.Address?.Trim();
        branch.City = request.City?.Trim();
        branch.Phone = request.Phone is null ? null : PhoneNormalizer.Normalize(request.Phone);
        branch.Timezone = request.Timezone?.Trim();
        branch.Tin = request.Tin?.Trim();
        branch.IsActive = request.IsActive;
        branch.UpdatedAt = DateTime.UtcNow;

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<BranchResponse>.Success(Map(branch));
    }

    public async Task<Result<BankAccountResponse>> UpsertBankAccountAsync(Guid userId, Guid branchId, UpsertBranchBankAccountRequest request, CancellationToken cancellationToken = default)
    {
        var branch = await branchRepository.GetByIdAsync(branchId, cancellationToken);

        if (branch is null)
        {
            return Result<BankAccountResponse>.Failure("Branch not found.");
        }

        if (branch.Organization.SettlementLevel != SettlementLevel.Branch)
        {
            return Result<BankAccountResponse>.Failure("Organization uses organization-level settlement.");
        }

        var branchMember = await membershipRepository.GetBranchMemberAsync(branchId, userId, cancellationToken);
        var orgMember = await membershipRepository.GetOrganizationMemberAsync(branch.OrganizationId, userId, cancellationToken);

        var canManage = branchMember?.Role == BranchRole.BranchManager
            || orgMember?.Role is OrganizationRole.Owner or OrganizationRole.OrgAdmin;

        if (!canManage)
        {
            return Result<BankAccountResponse>.Failure("Insufficient permissions.");
        }

        if (branch.BankAccount is null)
        {
            branch.BankAccount = new BranchBankAccount
            {
                Id = Guid.NewGuid(),
                BranchId = branch.Id,
                BankName = request.BankName.Trim(),
                AccountNumber = request.AccountNumber.Trim(),
                AccountHolderName = request.AccountHolderName.Trim(),
                BranchCode = request.BranchCode?.Trim(),
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                CreatedById = userId,
            };
        }
        else
        {
            branch.BankAccount.BankName = request.BankName.Trim();
            branch.BankAccount.AccountNumber = request.AccountNumber.Trim();
            branch.BankAccount.AccountHolderName = request.AccountHolderName.Trim();
            branch.BankAccount.BranchCode = request.BranchCode?.Trim();
            branch.BankAccount.UpdatedAt = DateTime.UtcNow;
        }
        branch.UpdatedAt = DateTime.UtcNow;

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<BankAccountResponse>.Success(new BankAccountResponse(
            branch.BankAccount.Id,
            branch.BankAccount.BankName,
            branch.BankAccount.AccountNumber,
            branch.BankAccount.AccountHolderName,
            branch.BankAccount.BranchCode));
    }

    private static BranchResponse Map(Branch branch) =>
        new(
            branch.Id,
            branch.OrganizationId,
            branch.Name,
            branch.Address,
            branch.City,
            branch.Phone,
            branch.Timezone,
            branch.Tin,
            branch.EffectiveTin,
            branch.IsActive,
            branch.CreatedAt);
}
