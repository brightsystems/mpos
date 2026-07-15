namespace MposApi.Contracts.Invoices;

public sealed record FiscalInvoiceResponse(
    Guid Id,
    Guid OrderId,
    string Status,
    string? Irn,
    string? SignedQr,
    string? SalesReceiptRrn,
    string? DocumentNumber,
    string? TransactionType,
    string? FailureReason,
    DateTime? SubmittedAt,
    DateTime? NotifiedAt,
    string? NotificationPhone);

public sealed record UpsertOrganizationMorSettingsRequest(
    string? MorClientId,
    string? MorClientSecret,
    string? MorApiKey,
    string SellerLegalName,
    string SellerEmail,
    string SellerPhone,
    string SellerRegion,
    string SellerWoreda,
    string SellerVatNumber,
    string SystemNumber,
    string SystemType = "POS",
    string? MorBaseUrl = null);

public sealed record OrganizationMorSettingsResponse(
    Guid OrganizationId,
    bool IsConfigured,
    string SellerLegalName,
    string SellerEmail,
    string SellerPhone,
    string SellerRegion,
    string SellerWoreda,
    string SellerVatNumber,
    string SystemNumber,
    string SystemType,
    long DocumentNumber,
    long InvoiceCounter,
    string? MorBaseUrl);

public sealed record ResendInvoiceNotificationRequest(string? Phone = null);
