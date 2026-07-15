namespace MposApi.Application.Abstractions.Integrations;

public interface IChapaClient
{
    Task<ChapaInitializeResult> InitializePaymentAsync(ChapaInitializeRequest request, CancellationToken cancellationToken = default);

    Task<ChapaVerifyResult> VerifyPaymentAsync(string txRef, CancellationToken cancellationToken = default);
}

public sealed record ChapaInitializeRequest(
    decimal Amount,
    string Currency,
    string Email,
    string FirstName,
    string LastName,
    string PhoneNumber,
    string TxRef,
    string CallbackUrl,
    string ReturnUrl);

public sealed record ChapaInitializeResult(bool Success, string? CheckoutUrl, string? Message);

public sealed record ChapaVerifyResult(bool Success, string? Status, string? Reference);

public interface IMorEInvoiceClient
{
    Task<MorAuthResult> LoginAsync(MorAuthRequest request, CancellationToken cancellationToken = default);

    Task<MorRegisterResult> RegisterInvoiceAsync(string accessToken, object payload, string baseUrl, CancellationToken cancellationToken = default);

    Task<MorSalesReceiptResult> RegisterSalesReceiptAsync(string accessToken, object payload, string baseUrl, CancellationToken cancellationToken = default);

    Task<MorVerifyResult> VerifyInvoiceAsync(string accessToken, string irn, string baseUrl, CancellationToken cancellationToken = default);
}

public sealed record MorAuthRequest(
    string ClientId,
    string ClientSecret,
    string ApiKey,
    string Tin,
    string BaseUrl);

public sealed record MorAuthResult(bool Success, string? AccessToken, string? RefreshToken, int? ExpiresIn, string? Error);

public sealed record MorRegisterResult(
    bool Success,
    string? Irn,
    string? SignedQr,
    string? SignedInvoice,
    string? DocumentNumber,
    string? Status,
    string? Error);

public sealed record MorSalesReceiptResult(bool Success, string? Rrn, string? Qr, string? Error);

public sealed record MorVerifyResult(bool Success, string? Irn, string? Error);

public interface ITelebirrClient
{
    Task<TelebirrInitializeResult> InitializePaymentAsync(TelebirrInitializeRequest request, CancellationToken cancellationToken = default);

    Task<TelebirrVerifyResult> VerifyPaymentAsync(TelebirrCredentials credentials, string outTradeNo, CancellationToken cancellationToken = default);
}

public sealed record TelebirrCredentials(
    string FabricAppId,
    string FabricAppSecret,
    string MerchantAppId,
    string MerchantCode,
    string PrivateKeyPem,
    string BaseUrl,
    string WebBaseUrl);

public sealed record TelebirrInitializeRequest(
    TelebirrCredentials Credentials,
    decimal Amount,
    string OutTradeNo,
    string Title,
    string NotifyUrl,
    string ReturnUrl);

public sealed record TelebirrInitializeResult(bool Success, string? PrepayId, string? CheckoutUrl, string? Message);

public sealed record TelebirrVerifyResult(bool Success, string? Status, string? TransId);

public interface IMorTokenCache
{
    Task<string?> GetAccessTokenAsync(Guid organizationId, CancellationToken cancellationToken = default);

    Task SetAccessTokenAsync(Guid organizationId, string accessToken, TimeSpan ttl, CancellationToken cancellationToken = default);

    Task<string?> GetRefreshTokenAsync(Guid organizationId, CancellationToken cancellationToken = default);

    Task SetRefreshTokenAsync(Guid organizationId, string refreshToken, CancellationToken cancellationToken = default);
}

public interface IInvoiceNotifier
{
    Task SendInvoiceLinkAsync(string phone, string orderNumber, string? irn, string? invoiceUrl, CancellationToken cancellationToken = default);
}
