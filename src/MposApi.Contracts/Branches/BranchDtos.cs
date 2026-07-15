namespace MposApi.Contracts.Branches;

public sealed record CreateBranchRequest(
    string Name,
    string? Address = null,
    string? City = null,
    string? Phone = null,
    string? Timezone = null,
    string? Tin = null);

public sealed record UpdateBranchRequest(
    string Name,
    string? Address,
    string? City,
    string? Phone,
    string? Timezone,
    string? Tin,
    bool IsActive);

public sealed record BranchResponse(
    Guid Id,
    Guid OrganizationId,
    string Name,
    string? Address,
    string? City,
    string? Phone,
    string? Timezone,
    string? Tin,
    string EffectiveTin,
    bool IsActive,
    DateTime CreatedAt);

public sealed record UpsertBranchBankAccountRequest(
    string BankName,
    string AccountNumber,
    string AccountHolderName,
    string? BranchCode = null);
