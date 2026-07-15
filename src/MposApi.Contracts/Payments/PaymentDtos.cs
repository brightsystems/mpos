namespace MposApi.Contracts.Payments;

public sealed record InitiateChapaPaymentRequest(
    string CustomerPhone,
    string? CustomerEmail = null,
    string? CustomerName = null,
    string? CustomerTin = null,
    bool UseNativeSdk = false);

public sealed record ChapaPaymentInitResponse(
    Guid PaymentId,
    string TxRef,
    string CheckoutUrl,
    decimal Amount);

public sealed record ChapaWebhookPayload(
    string? Event,
    string? TxRef,
    string? Status,
    string? Reference);

public sealed record InitiateTelebirrPaymentRequest(
    string CustomerPhone,
    string? CustomerName = null,
    string? CustomerTin = null);

public sealed record TelebirrPaymentInitResponse(
    Guid PaymentId,
    string OutTradeNo,
    string CheckoutUrl,
    decimal Amount);

public sealed record TelebirrWebhookPayload(
    string? OutTradeNo,
    string? MerchOrderId,
    string? TransId,
    string? TradeStatus,
    string? TotalAmount,
    string? Sign);

public sealed record PaymentStatusResponse(
    Guid PaymentId,
    Guid OrderId,
    string Method,
    string Status,
    decimal Amount,
    string? ChapaTxRef,
    string? CheckoutUrl,
    DateTime? PaidAt);

public sealed record SettlementResponse(
    Guid Id,
    Guid PaymentId,
    decimal GrossAmount,
    decimal PlatformFeeAmount,
    decimal NetMerchantAmount,
    string SettlementTarget,
    Guid SettlementTargetId,
    string PayoutStatus,
    DateTime CreatedAt);

public sealed record OrganizationPaymentSettingsResponse(
    Guid OrganizationId,
    bool EnableCash,
    bool EnableChapa,
    bool EnableTelebirr,
    bool HasTelebirrCredentials,
    string? TelebirrFabricAppId,
    string? TelebirrMerchantAppId,
    string? TelebirrMerchantCode,
    string? TelebirrBaseUrl,
    string? TelebirrWebBaseUrl);

public sealed record UpsertOrganizationPaymentSettingsRequest(
    bool EnableCash,
    bool EnableChapa,
    bool EnableTelebirr,
    string? TelebirrFabricAppId = null,
    string? TelebirrFabricAppSecret = null,
    string? TelebirrMerchantAppId = null,
    string? TelebirrMerchantCode = null,
    string? TelebirrPrivateKeyPem = null,
    string? TelebirrBaseUrl = null,
    string? TelebirrWebBaseUrl = null);

public sealed record BranchPaymentMethodsResponse(
    bool Cash,
    bool Chapa,
    bool Telebirr);
