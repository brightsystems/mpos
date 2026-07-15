namespace MposApi.Contracts.Organizations;

public sealed record CreateOrganizationRequest(
    string Name,
    string Type,
    string Tin,
    string SettlementLevel = "Organization");

public sealed record UpdateOrganizationRequest(
    string Name,
    string Type,
    string Tin,
    string SettlementLevel);

public sealed record OrganizationResponse(
    Guid Id,
    string Name,
    string Type,
    string Tin,
    string SettlementLevel,
    decimal PlatformFeePercent,
    bool IsActive,
    DateTime CreatedAt);

public sealed record UpsertOrganizationBankAccountRequest(
    string BankName,
    string AccountNumber,
    string AccountHolderName,
    string? BranchCode = null);

public sealed record BankAccountResponse(
    Guid Id,
    string BankName,
    string AccountNumber,
    string AccountHolderName,
    string? BranchCode);
