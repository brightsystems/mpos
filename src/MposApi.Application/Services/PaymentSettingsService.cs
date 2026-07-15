using MposApi.Application.Abstractions.Persistence;
using MposApi.Application.Common;
using MposApi.Contracts.Payments;
using MposApi.Domain.Entities;
using MposApi.Domain.Enums;
using Microsoft.Extensions.Configuration;

namespace MposApi.Application.Services;

public interface IPaymentSettingsService
{
    Task<Result<OrganizationPaymentSettingsResponse>> GetAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default);

    Task<Result<OrganizationPaymentSettingsResponse>> UpsertAsync(
        Guid userId,
        IReadOnlyList<string> roles,
        Guid organizationId,
        UpsertOrganizationPaymentSettingsRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<BranchPaymentMethodsResponse>> GetBranchPaymentMethodsAsync(
        Guid userId,
        Guid branchId,
        CancellationToken cancellationToken = default);

    Task<OrganizationPaymentSettings> GetOrCreateAsync(Guid organizationId, CancellationToken cancellationToken = default);
}

public sealed class PaymentSettingsService(
    IOrganizationRepository organizationRepository,
    IBranchRepository branchRepository,
    IMembershipRepository membershipRepository,
    IPaymentSettingsRepository paymentSettingsRepository,
    IUnitOfWork unitOfWork,
    IConfiguration configuration) : IPaymentSettingsService
{
    public async Task<Result<OrganizationPaymentSettingsResponse>> GetAsync(
        Guid userId,
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        if (!await organizationRepository.UserHasReadAccessAsync(userId, organizationId, cancellationToken))
        {
            return Result<OrganizationPaymentSettingsResponse>.Failure("Organization not found or access denied.");
        }

        var settings = await GetOrCreateAsync(organizationId, cancellationToken);
        return Result<OrganizationPaymentSettingsResponse>.Success(Map(settings));
    }

    public async Task<Result<OrganizationPaymentSettingsResponse>> UpsertAsync(
        Guid userId,
        IReadOnlyList<string> roles,
        Guid organizationId,
        UpsertOrganizationPaymentSettingsRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!AccessHelper.CanManageOrgTaxes(roles))
        {
            return Result<OrganizationPaymentSettingsResponse>.Failure("Insufficient permissions.");
        }

        var member = await membershipRepository.GetOrganizationMemberAsync(organizationId, userId, cancellationToken);
        if (member is null || member.Role is not (OrganizationRole.Owner or OrganizationRole.OrgAdmin))
        {
            return Result<OrganizationPaymentSettingsResponse>.Failure("Insufficient permissions.");
        }

        if (!request.EnableCash && !request.EnableChapa && !request.EnableTelebirr)
        {
            return Result<OrganizationPaymentSettingsResponse>.Failure("At least one payment method must be enabled.");
        }

        var settings = await GetOrCreateAsync(organizationId, cancellationToken);
        settings.EnableCash = request.EnableCash;
        settings.EnableChapa = request.EnableChapa;
        settings.EnableTelebirr = request.EnableTelebirr;

        if (!string.IsNullOrWhiteSpace(request.TelebirrFabricAppId))
        {
            settings.TelebirrFabricAppId = request.TelebirrFabricAppId.Trim();
        }

        if (!string.IsNullOrWhiteSpace(request.TelebirrFabricAppSecret))
        {
            settings.TelebirrFabricAppSecret = request.TelebirrFabricAppSecret.Trim();
        }

        if (!string.IsNullOrWhiteSpace(request.TelebirrMerchantAppId))
        {
            settings.TelebirrMerchantAppId = request.TelebirrMerchantAppId.Trim();
        }

        if (!string.IsNullOrWhiteSpace(request.TelebirrMerchantCode))
        {
            settings.TelebirrMerchantCode = request.TelebirrMerchantCode.Trim();
        }

        if (!string.IsNullOrWhiteSpace(request.TelebirrPrivateKeyPem))
        {
            settings.TelebirrPrivateKeyPem = request.TelebirrPrivateKeyPem.Trim();
        }

        settings.TelebirrBaseUrl = string.IsNullOrWhiteSpace(request.TelebirrBaseUrl) ? settings.TelebirrBaseUrl : request.TelebirrBaseUrl.Trim();
        settings.TelebirrWebBaseUrl = string.IsNullOrWhiteSpace(request.TelebirrWebBaseUrl) ? settings.TelebirrWebBaseUrl : request.TelebirrWebBaseUrl.Trim();
        settings.UpdatedAt = DateTime.UtcNow;

        if (settings.EnableTelebirr && !HasTelebirrCredentials(settings) && !configuration.GetValue("Telebirr:UseMock", false))
        {
            return Result<OrganizationPaymentSettingsResponse>.Failure(
                "Telebirr credentials are required when Telebirr is enabled (fabric app id/secret, merchant app id, merchant code, private key).");
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<OrganizationPaymentSettingsResponse>.Success(Map(settings));
    }

    public async Task<Result<BranchPaymentMethodsResponse>> GetBranchPaymentMethodsAsync(
        Guid userId,
        Guid branchId,
        CancellationToken cancellationToken = default)
    {
        var branch = await branchRepository.GetByIdAsync(branchId, cancellationToken);
        if (branch is null || !await branchRepository.UserHasAccessAsync(userId, branchId, cancellationToken))
        {
            return Result<BranchPaymentMethodsResponse>.Failure("Branch not found or access denied.");
        }

        var settings = await GetOrCreateAsync(branch.OrganizationId, cancellationToken);
        var useMock = configuration.GetValue("Telebirr:UseMock", false);

        return Result<BranchPaymentMethodsResponse>.Success(new BranchPaymentMethodsResponse(
            settings.EnableCash,
            settings.EnableChapa,
            IsTelebirrReady(settings, useMock)));
    }

    public async Task<OrganizationPaymentSettings> GetOrCreateAsync(Guid organizationId, CancellationToken cancellationToken = default)
    {
        var existing = await paymentSettingsRepository.GetByOrganizationIdAsync(organizationId, cancellationToken);
        if (existing is not null)
        {
            return existing;
        }

        var created = new OrganizationPaymentSettings
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            EnableCash = true,
            EnableChapa = true,
            EnableTelebirr = false,
        };
        await paymentSettingsRepository.AddAsync(created, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return created;
    }

    public static bool HasTelebirrCredentials(OrganizationPaymentSettings settings) =>
        !string.IsNullOrWhiteSpace(settings.TelebirrFabricAppId)
        && !string.IsNullOrWhiteSpace(settings.TelebirrFabricAppSecret)
        && !string.IsNullOrWhiteSpace(settings.TelebirrMerchantAppId)
        && !string.IsNullOrWhiteSpace(settings.TelebirrMerchantCode)
        && !string.IsNullOrWhiteSpace(settings.TelebirrPrivateKeyPem);

    /// <summary>Whether Telebirr can be offered at POS (enabled + credentials or Dev mock).</summary>
    public static bool IsTelebirrReady(OrganizationPaymentSettings settings, bool useMock) =>
        settings.EnableTelebirr && (HasTelebirrCredentials(settings) || useMock);

    public static string? RefuseCashIfDisabled(OrganizationPaymentSettings settings) =>
        settings.EnableCash ? null : "Cash payments are disabled for this organization.";

    public static string? RefuseChapaIfDisabled(OrganizationPaymentSettings settings) =>
        settings.EnableChapa ? null : "Chapa is disabled for this organization.";

    public static string? RefuseTelebirrIfUnavailable(OrganizationPaymentSettings settings, bool useMock)
    {
        if (!settings.EnableTelebirr)
        {
            return "Telebirr is disabled for this organization.";
        }

        if (!HasTelebirrCredentials(settings) && !useMock)
        {
            return "Telebirr credentials are not configured.";
        }

        return null;
    }

    private OrganizationPaymentSettingsResponse Map(OrganizationPaymentSettings settings)
    {
        var useMock = configuration.GetValue("Telebirr:UseMock", false);
        return new(
            settings.OrganizationId,
            settings.EnableCash,
            settings.EnableChapa,
            settings.EnableTelebirr,
            HasTelebirrCredentials(settings) || useMock,
            settings.TelebirrFabricAppId,
            settings.TelebirrMerchantAppId,
            settings.TelebirrMerchantCode,
            settings.TelebirrBaseUrl,
            settings.TelebirrWebBaseUrl);
    }
}
