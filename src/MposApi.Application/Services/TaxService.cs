using MposApi.Application.Abstractions.Persistence;
using MposApi.Application.Common;
using MposApi.Contracts.Taxes;
using MposApi.Domain.Entities;
using MposApi.Domain.Enums;

namespace MposApi.Application.Services;

public interface ITaxService
{
    Task<Result<IReadOnlyList<TaxDefinitionDto>>> ListAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default);

    Task<Result<TaxDefinitionDto>> CreateAsync(
        Guid userId,
        IReadOnlyList<string> roles,
        Guid organizationId,
        CreateTaxDefinitionRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<TaxDefinitionDto>> UpdateAsync(
        Guid userId,
        IReadOnlyList<string> roles,
        Guid organizationId,
        Guid taxId,
        UpdateTaxDefinitionRequest request,
        CancellationToken cancellationToken = default);

    Task<Result> DeactivateAsync(
        Guid userId,
        IReadOnlyList<string> roles,
        Guid organizationId,
        Guid taxId,
        CancellationToken cancellationToken = default);
}

public sealed class TaxService(
    IOrganizationRepository organizationRepository,
    IMembershipRepository membershipRepository,
    ITaxRepository taxRepository,
    IUnitOfWork unitOfWork) : ITaxService
{
    public async Task<Result<IReadOnlyList<TaxDefinitionDto>>> ListAsync(
        Guid userId,
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        if (!await organizationRepository.UserHasReadAccessAsync(userId, organizationId, cancellationToken))
        {
            return Result<IReadOnlyList<TaxDefinitionDto>>.Failure("Organization not found or access denied.");
        }

        var taxes = await taxRepository.GetByOrganizationAsync(organizationId, activeOnly: false, cancellationToken);

        return Result<IReadOnlyList<TaxDefinitionDto>>.Success(taxes.Select(Map).ToList());
    }

    public async Task<Result<TaxDefinitionDto>> CreateAsync(
        Guid userId,
        IReadOnlyList<string> roles,
        Guid organizationId,
        CreateTaxDefinitionRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!AccessHelper.CanManageOrgTaxes(roles))
        {
            return Result<TaxDefinitionDto>.Failure("Insufficient permissions.");
        }

        var member = await membershipRepository.GetOrganizationMemberAsync(organizationId, userId, cancellationToken);

        if (member is null || member.Role is not (OrganizationRole.Owner or OrganizationRole.OrgAdmin))
        {
            return Result<TaxDefinitionDto>.Failure("Insufficient permissions.");
        }

        if (!await organizationRepository.UserHasAccessAsync(userId, organizationId, cancellationToken))
        {
            return Result<TaxDefinitionDto>.Failure("Organization not found or access denied.");
        }

        var validation = ValidateRequest(request.Name, request.Code, request.RatePercent, request.MorTaxCode);

        if (validation is not null)
        {
            return Result<TaxDefinitionDto>.Failure(validation);
        }

        var code = request.Code.Trim().ToUpperInvariant();
        var existing = await taxRepository.GetByOrganizationAndCodeAsync(organizationId, code, cancellationToken);

        if (existing is not null)
        {
            return Result<TaxDefinitionDto>.Failure("A tax with this code already exists for the organization.");
        }

        var tax = new TaxDefinition
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            Name = request.Name.Trim(),
            Code = code,
            RatePercent = request.RatePercent,
            MorTaxCode = string.IsNullOrWhiteSpace(request.MorTaxCode) ? null : request.MorTaxCode.Trim().ToUpperInvariant(),
            SortOrder = request.SortOrder,
            IsActive = true,
            CreatedById = userId,
        };

        await taxRepository.AddAsync(tax, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<TaxDefinitionDto>.Success(Map(tax));
    }

    public async Task<Result<TaxDefinitionDto>> UpdateAsync(
        Guid userId,
        IReadOnlyList<string> roles,
        Guid organizationId,
        Guid taxId,
        UpdateTaxDefinitionRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!AccessHelper.CanManageOrgTaxes(roles))
        {
            return Result<TaxDefinitionDto>.Failure("Insufficient permissions.");
        }

        var member = await membershipRepository.GetOrganizationMemberAsync(organizationId, userId, cancellationToken);

        if (member is null || member.Role is not (OrganizationRole.Owner or OrganizationRole.OrgAdmin))
        {
            return Result<TaxDefinitionDto>.Failure("Insufficient permissions.");
        }

        var tax = await taxRepository.GetByIdAsync(taxId, cancellationToken);

        if (tax is null || tax.OrganizationId != organizationId)
        {
            return Result<TaxDefinitionDto>.Failure("Tax not found.");
        }

        var validation = ValidateRequest(request.Name, request.Code, request.RatePercent, request.MorTaxCode);

        if (validation is not null)
        {
            return Result<TaxDefinitionDto>.Failure(validation);
        }

        var code = request.Code.Trim().ToUpperInvariant();
        var conflict = await taxRepository.GetByOrganizationAndCodeAsync(organizationId, code, cancellationToken);

        if (conflict is not null && conflict.Id != tax.Id)
        {
            return Result<TaxDefinitionDto>.Failure("A tax with this code already exists for the organization.");
        }

        tax.Name = request.Name.Trim();
        tax.Code = code;
        tax.RatePercent = request.RatePercent;
        tax.MorTaxCode = string.IsNullOrWhiteSpace(request.MorTaxCode) ? null : request.MorTaxCode.Trim().ToUpperInvariant();
        tax.IsActive = request.IsActive;
        tax.SortOrder = request.SortOrder;
        tax.UpdatedAt = DateTime.UtcNow;

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<TaxDefinitionDto>.Success(Map(tax));
    }

    public async Task<Result> DeactivateAsync(
        Guid userId,
        IReadOnlyList<string> roles,
        Guid organizationId,
        Guid taxId,
        CancellationToken cancellationToken = default)
    {
        if (!AccessHelper.CanManageOrgTaxes(roles))
        {
            return Result.Failure("Insufficient permissions.");
        }

        var member = await membershipRepository.GetOrganizationMemberAsync(organizationId, userId, cancellationToken);

        if (member is null || member.Role is not (OrganizationRole.Owner or OrganizationRole.OrgAdmin))
        {
            return Result.Failure("Insufficient permissions.");
        }

        var tax = await taxRepository.GetByIdAsync(taxId, cancellationToken);

        if (tax is null || tax.OrganizationId != organizationId)
        {
            return Result.Failure("Tax not found.");
        }

        tax.IsActive = false;
        tax.UpdatedAt = DateTime.UtcNow;
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    private static string? ValidateRequest(string name, string code, decimal ratePercent, string? morTaxCode)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "Tax name is required.";
        }

        if (string.IsNullOrWhiteSpace(code))
        {
            return "Tax code is required.";
        }

        if (ratePercent < 0 || ratePercent > 100)
        {
            return "Rate percent must be between 0 and 100.";
        }

        if (morTaxCode is { Length: > 50 })
        {
            return "MoR tax code is too long.";
        }

        return null;
    }

    private static TaxDefinitionDto Map(TaxDefinition tax) =>
        new(
            tax.Id,
            tax.OrganizationId,
            tax.Name,
            tax.Code,
            tax.RatePercent,
            tax.MorTaxCode,
            tax.IsActive,
            tax.SortOrder,
            tax.UpdatedAt);
}
