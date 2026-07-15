using MposApi.Application.Services;
using MposApi.Domain.Entities;

namespace MposApi.Tests;

public class PaymentSettingsGateTests
{
    [Fact]
    public void RefuseCashIfDisabled_WhenCashOff()
    {
        var settings = new OrganizationPaymentSettings { EnableCash = false };

        Assert.Equal(
            "Cash payments are disabled for this organization.",
            PaymentSettingsService.RefuseCashIfDisabled(settings));
    }

    [Fact]
    public void RefuseChapaIfDisabled_WhenChapaOff()
    {
        var settings = new OrganizationPaymentSettings { EnableChapa = false };

        Assert.Equal(
            "Chapa is disabled for this organization.",
            PaymentSettingsService.RefuseChapaIfDisabled(settings));
    }

    [Fact]
    public void RefuseTelebirrIfUnavailable_WhenDisabled()
    {
        var settings = new OrganizationPaymentSettings { EnableTelebirr = false };

        Assert.Equal(
            "Telebirr is disabled for this organization.",
            PaymentSettingsService.RefuseTelebirrIfUnavailable(settings, useMock: true));
    }

    [Fact]
    public void RefuseTelebirrIfUnavailable_WhenMissingCredentialsAndNotMock()
    {
        var settings = new OrganizationPaymentSettings { EnableTelebirr = true };

        Assert.Equal(
            "Telebirr credentials are not configured.",
            PaymentSettingsService.RefuseTelebirrIfUnavailable(settings, useMock: false));
    }

    [Fact]
    public void RefuseTelebirrIfUnavailable_AllowsMockWithoutCredentials()
    {
        var settings = new OrganizationPaymentSettings { EnableTelebirr = true };

        Assert.Null(PaymentSettingsService.RefuseTelebirrIfUnavailable(settings, useMock: true));
        Assert.True(PaymentSettingsService.IsTelebirrReady(settings, useMock: true));
    }

    [Fact]
    public void HasTelebirrCredentials_RequiresAllFields()
    {
        var settings = new OrganizationPaymentSettings
        {
            TelebirrFabricAppId = "fab",
            TelebirrFabricAppSecret = "sec",
            TelebirrMerchantAppId = "mer",
            TelebirrMerchantCode = "code",
            TelebirrPrivateKeyPem = "-----BEGIN PRIVATE KEY-----\nAB\n-----END PRIVATE KEY-----",
        };

        Assert.True(PaymentSettingsService.HasTelebirrCredentials(settings));
        Assert.Null(PaymentSettingsService.RefuseTelebirrIfUnavailable(
            new OrganizationPaymentSettings
            {
                EnableTelebirr = true,
                TelebirrFabricAppId = settings.TelebirrFabricAppId,
                TelebirrFabricAppSecret = settings.TelebirrFabricAppSecret,
                TelebirrMerchantAppId = settings.TelebirrMerchantAppId,
                TelebirrMerchantCode = settings.TelebirrMerchantCode,
                TelebirrPrivateKeyPem = settings.TelebirrPrivateKeyPem,
            },
            useMock: false));
    }
}
