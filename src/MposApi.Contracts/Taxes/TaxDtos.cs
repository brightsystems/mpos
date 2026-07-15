namespace MposApi.Contracts.Taxes;

public sealed record TaxDefinitionDto(
    Guid Id,
    Guid OrganizationId,
    string Name,
    string Code,
    decimal RatePercent,
    string? MorTaxCode,
    bool IsActive,
    int SortOrder,
    DateTime UpdatedAt);

public sealed record CreateTaxDefinitionRequest(
    string Name,
    string Code,
    decimal RatePercent,
    string? MorTaxCode = null,
    int SortOrder = 0);

public sealed record UpdateTaxDefinitionRequest(
    string Name,
    string Code,
    decimal RatePercent,
    string? MorTaxCode,
    bool IsActive,
    int SortOrder);

public sealed record MenuItemTaxDto(
    Guid Id,
    string Name,
    string Code,
    decimal RatePercent,
    string? MorTaxCode);
