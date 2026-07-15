using MposApi.Application.Abstractions;
using MposApi.Application.Abstractions.Persistence;
using MposApi.Application.Common;
using MposApi.Contracts.Branches;
using MposApi.Contracts.Organizations;
using MposApi.Domain.Entities;
using MposApi.Domain.Enums;

namespace MposApi.Application.Services;

public sealed class OrganizationService(
    IOrganizationRepository organizationRepository,
    IMembershipRepository membershipRepository,
    ITaxRepository taxRepository,
    IPaymentSettingsRepository paymentSettingsRepository,
    IUnitOfWork unitOfWork) : IOrganizationService
{
    public async Task<Result<OrganizationResponse>> CreateAsync(Guid userId, CreateOrganizationRequest request, CancellationToken cancellationToken = default)
    {
        if (!Enum.TryParse<OrganizationType>(request.Type, true, out var orgType))
        {
            return Result<OrganizationResponse>.Failure("Invalid organization type.");
        }

        if (!Enum.TryParse<SettlementLevel>(request.SettlementLevel, true, out var settlementLevel))
        {
            return Result<OrganizationResponse>.Failure("Invalid settlement level.");
        }

        var organization = new Organization
        {
            Id = Guid.NewGuid(),
            Name = request.Name.Trim(),
            Type = orgType,
            Tin = request.Tin.Trim(),
            SettlementLevel = settlementLevel,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            CreatedById = userId,
        };

        await organizationRepository.AddAsync(organization, cancellationToken);
        await membershipRepository.AddOrganizationMemberAsync(new OrganizationMember
        {
            Id = Guid.NewGuid(),
            OrganizationId = organization.Id,
            UserId = userId,
            Role = OrganizationRole.Owner,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            CreatedById = userId,
        }, cancellationToken);

        await taxRepository.AddRangeAsync(TaxCalculator.CreateDefaultDefinitions(organization.Id, userId), cancellationToken);
        await paymentSettingsRepository.AddAsync(new OrganizationPaymentSettings
        {
            Id = Guid.NewGuid(),
            OrganizationId = organization.Id,
            EnableCash = true,
            EnableChapa = true,
            EnableTelebirr = false,
            CreatedById = userId,
        }, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<OrganizationResponse>.Success(Map(organization));
    }

    public async Task<Result<OrganizationResponse>> GetByIdAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default)
    {
        if (!await organizationRepository.UserHasReadAccessAsync(userId, organizationId, cancellationToken))
        {
            return Result<OrganizationResponse>.Failure("Organization not found or access denied.");
        }

        var organization = await organizationRepository.GetByIdAsync(organizationId, cancellationToken);

        if (organization is null)
        {
            return Result<OrganizationResponse>.Failure("Organization not found.");
        }

        return Result<OrganizationResponse>.Success(Map(organization));
    }

    public async Task<Result<IReadOnlyList<OrganizationResponse>>> GetMyOrganizationsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var organizations = await organizationRepository.GetByUserIdAsync(userId, cancellationToken);

        return Result<IReadOnlyList<OrganizationResponse>>.Success(organizations.Select(Map).ToList());
    }

    public async Task<Result<OrganizationResponse>> UpdateAsync(Guid userId, Guid organizationId, UpdateOrganizationRequest request, CancellationToken cancellationToken = default)
    {
        var member = await membershipRepository.GetOrganizationMemberAsync(organizationId, userId, cancellationToken);

        if (member is null || member.Role is not (OrganizationRole.Owner or OrganizationRole.OrgAdmin))
        {
            return Result<OrganizationResponse>.Failure("Insufficient permissions.");
        }

        var organization = await organizationRepository.GetByIdAsync(organizationId, cancellationToken);

        if (organization is null)
        {
            return Result<OrganizationResponse>.Failure("Organization not found.");
        }

        if (!Enum.TryParse<OrganizationType>(request.Type, true, out var orgType))
        {
            return Result<OrganizationResponse>.Failure("Invalid organization type.");
        }

        if (!Enum.TryParse<SettlementLevel>(request.SettlementLevel, true, out var settlementLevel))
        {
            return Result<OrganizationResponse>.Failure("Invalid settlement level.");
        }

        organization.Name = request.Name.Trim();
        organization.Type = orgType;
        organization.Tin = request.Tin.Trim();
        organization.SettlementLevel = settlementLevel;
        organization.UpdatedAt = DateTime.UtcNow;

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<OrganizationResponse>.Success(Map(organization));
    }

    public async Task<Result<BankAccountResponse>> UpsertBankAccountAsync(Guid userId, Guid organizationId, UpsertOrganizationBankAccountRequest request, CancellationToken cancellationToken = default)
    {
        var member = await membershipRepository.GetOrganizationMemberAsync(organizationId, userId, cancellationToken);

        if (member is null || member.Role is not (OrganizationRole.Owner or OrganizationRole.OrgAdmin))
        {
            return Result<BankAccountResponse>.Failure("Insufficient permissions.");
        }

        var organization = await organizationRepository.GetByIdAsync(organizationId, cancellationToken);

        if (organization is null)
        {
            return Result<BankAccountResponse>.Failure("Organization not found.");
        }

        if (organization.SettlementLevel != SettlementLevel.Organization)
        {
            return Result<BankAccountResponse>.Failure("Organization uses branch-level settlement.");
        }

        if (organization.BankAccount is null)
        {
            organization.BankAccount = new OrganizationBankAccount
            {
                Id = Guid.NewGuid(),
                OrganizationId = organization.Id,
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
            organization.BankAccount.BankName = request.BankName.Trim();
            organization.BankAccount.AccountNumber = request.AccountNumber.Trim();
            organization.BankAccount.AccountHolderName = request.AccountHolderName.Trim();
            organization.BankAccount.BranchCode = request.BranchCode?.Trim();
            organization.BankAccount.UpdatedAt = DateTime.UtcNow;
        }
        organization.UpdatedAt = DateTime.UtcNow;

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<BankAccountResponse>.Success(new BankAccountResponse(
            organization.BankAccount.Id,
            organization.BankAccount.BankName,
            organization.BankAccount.AccountNumber,
            organization.BankAccount.AccountHolderName,
            organization.BankAccount.BranchCode));
    }

    public async Task<Result<BankAccountResponse?>> GetBankAccountAsync(
        Guid userId,
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        var member = await membershipRepository.GetOrganizationMemberAsync(organizationId, userId, cancellationToken);

        if (member is null || member.Role is not (OrganizationRole.Owner or OrganizationRole.OrgAdmin))
        {
            return Result<BankAccountResponse?>.Failure("Insufficient permissions.");
        }

        var organization = await organizationRepository.GetByIdAsync(organizationId, cancellationToken);

        if (organization is null)
        {
            return Result<BankAccountResponse?>.Failure("Organization not found.");
        }

        if (organization.BankAccount is null)
        {
            return Result<BankAccountResponse?>.Success(null);
        }

        return Result<BankAccountResponse?>.Success(new BankAccountResponse(
            organization.BankAccount.Id,
            organization.BankAccount.BankName,
            organization.BankAccount.AccountNumber,
            organization.BankAccount.AccountHolderName,
            organization.BankAccount.BranchCode));
    }

    private static OrganizationResponse Map(Organization organization) =>
        new(
            organization.Id,
            organization.Name,
            organization.Type.ToString(),
            organization.Tin,
            organization.SettlementLevel.ToString(),
            organization.PlatformFeePercent,
            organization.IsActive,
            organization.CreatedAt);
}
