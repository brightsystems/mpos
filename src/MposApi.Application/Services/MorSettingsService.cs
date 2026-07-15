using MposApi.Application.Abstractions.Persistence;
using MposApi.Application.Common;
using MposApi.Domain.Entities;
using MposApi.Domain.Enums;

namespace MposApi.Application.Services;

public interface IMorSettingsService
{
    Task<Result<Contracts.Invoices.OrganizationMorSettingsResponse>> UpsertAsync(
        Guid userId,
        IReadOnlyList<string> roles,
        Guid organizationId,
        Contracts.Invoices.UpsertOrganizationMorSettingsRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<Contracts.Invoices.OrganizationMorSettingsResponse>> GetAsync(
        Guid userId,
        Guid organizationId,
        CancellationToken cancellationToken = default);
}

public sealed class MorSettingsService(
    IOrganizationRepository organizationRepository,
    IMorSettingsRepository morSettingsRepository,
    IMembershipRepository membershipRepository,
    IUnitOfWork unitOfWork) : IMorSettingsService
{
    public async Task<Result<Contracts.Invoices.OrganizationMorSettingsResponse>> UpsertAsync(
        Guid userId,
        IReadOnlyList<string> roles,
        Guid organizationId,
        Contracts.Invoices.UpsertOrganizationMorSettingsRequest request,
        CancellationToken cancellationToken = default)
    {
        var member = await membershipRepository.GetOrganizationMemberAsync(organizationId, userId, cancellationToken);

        if (member is null || member.Role is not (OrganizationRole.Owner or OrganizationRole.OrgAdmin))
        {
            return Result<Contracts.Invoices.OrganizationMorSettingsResponse>.Failure("Insufficient permissions.");
        }

        if (!await organizationRepository.UserHasAccessAsync(userId, organizationId, cancellationToken))
        {
            return Result<Contracts.Invoices.OrganizationMorSettingsResponse>.Failure("Organization not found or access denied.");
        }

        var settings = await morSettingsRepository.GetByOrganizationIdAsync(organizationId, cancellationToken);

        if (settings is null)
        {
            settings = new OrganizationMorSettings
            {
                Id = Guid.NewGuid(),
                OrganizationId = organizationId,
                SellerLegalName = request.SellerLegalName.Trim(),
                SellerEmail = request.SellerEmail.Trim(),
                SellerPhone = PhoneNormalizer.Normalize(request.SellerPhone),
                SellerRegion = request.SellerRegion.Trim(),
                SellerWoreda = request.SellerWoreda.Trim(),
                SellerVatNumber = request.SellerVatNumber.Trim(),
                SystemNumber = request.SystemNumber.Trim(),
                SystemType = request.SystemType.Trim(),
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                CreatedById = userId,
            };

            await morSettingsRepository.AddAsync(settings, cancellationToken);
        }

        if (!string.IsNullOrWhiteSpace(request.MorClientId))
        {
            settings.MorClientId = request.MorClientId.Trim();
        }

        if (!string.IsNullOrWhiteSpace(request.MorClientSecret))
        {
            settings.MorClientSecret = request.MorClientSecret.Trim();
        }

        if (!string.IsNullOrWhiteSpace(request.MorApiKey))
        {
            settings.MorApiKey = request.MorApiKey.Trim();
        }

        settings.SellerLegalName = request.SellerLegalName.Trim();
        settings.SellerEmail = request.SellerEmail.Trim();
        settings.SellerPhone = PhoneNormalizer.Normalize(request.SellerPhone);
        settings.SellerRegion = request.SellerRegion.Trim();
        settings.SellerWoreda = request.SellerWoreda.Trim();
        settings.SellerVatNumber = request.SellerVatNumber.Trim();
        settings.SystemNumber = request.SystemNumber.Trim();
        settings.SystemType = request.SystemType.Trim();
        settings.MorBaseUrl = request.MorBaseUrl?.Trim();
        settings.UpdatedAt = DateTime.UtcNow;

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<Contracts.Invoices.OrganizationMorSettingsResponse>.Success(Map(settings));
    }

    public async Task<Result<Contracts.Invoices.OrganizationMorSettingsResponse>> GetAsync(
        Guid userId,
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        if (!await organizationRepository.UserHasReadAccessAsync(userId, organizationId, cancellationToken))
        {
            return Result<Contracts.Invoices.OrganizationMorSettingsResponse>.Failure("Organization not found or access denied.");
        }

        var settings = await morSettingsRepository.GetByOrganizationIdAsync(organizationId, cancellationToken);

        if (settings is null)
        {
            return Result<Contracts.Invoices.OrganizationMorSettingsResponse>.Success(
                new Contracts.Invoices.OrganizationMorSettingsResponse(
                    organizationId,
                    false,
                    string.Empty,
                    string.Empty,
                    string.Empty,
                    string.Empty,
                    string.Empty,
                    string.Empty,
                    string.Empty,
                    "POS",
                    0,
                    0,
                    null));
        }

        return Result<Contracts.Invoices.OrganizationMorSettingsResponse>.Success(Map(settings));
    }

    private static Contracts.Invoices.OrganizationMorSettingsResponse Map(OrganizationMorSettings settings) =>
        new(
            settings.OrganizationId,
            !string.IsNullOrWhiteSpace(settings.MorClientId),
            settings.SellerLegalName,
            settings.SellerEmail,
            settings.SellerPhone,
            settings.SellerRegion,
            settings.SellerWoreda,
            settings.SellerVatNumber,
            settings.SystemNumber,
            settings.SystemType,
            settings.DocumentNumber,
            settings.InvoiceCounter,
            settings.MorBaseUrl);
}
