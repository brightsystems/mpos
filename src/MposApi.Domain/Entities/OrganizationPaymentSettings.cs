using MposApi.Domain.Common;

namespace MposApi.Domain.Entities;

public class OrganizationPaymentSettings : AuditableEntity
{
    public Guid OrganizationId { get; set; }

    public Organization Organization { get; set; } = null!;

    public bool EnableCash { get; set; } = true;

    public bool EnableChapa { get; set; } = true;

    public bool EnableTelebirr { get; set; }

    public string? TelebirrFabricAppId { get; set; }

    public string? TelebirrFabricAppSecret { get; set; }

    public string? TelebirrMerchantAppId { get; set; }

    public string? TelebirrMerchantCode { get; set; }

    public string? TelebirrPrivateKeyPem { get; set; }

    public string? TelebirrBaseUrl { get; set; }

    public string? TelebirrWebBaseUrl { get; set; }
}
