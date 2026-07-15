using MposApi.Domain.Entities;

namespace MposApi.Application.Common;

public sealed record AppliedTaxRate(
    Guid TaxDefinitionId,
    string Name,
    string Code,
    decimal RatePercent,
    string? MorTaxCode);

public sealed record CalculatedLineTax(
    Guid TaxDefinitionId,
    string Name,
    string Code,
    decimal RatePercent,
    string? MorTaxCode,
    decimal Amount);

public static class TaxCalculator
{
    public static IReadOnlyList<CalculatedLineTax> CalculateLineTaxes(
        decimal lineSubtotal,
        IEnumerable<AppliedTaxRate> taxes)
    {
        return taxes
            .Select(tax => new CalculatedLineTax(
                tax.TaxDefinitionId,
                tax.Name,
                tax.Code,
                tax.RatePercent,
                tax.MorTaxCode,
                Math.Round(lineSubtotal * (tax.RatePercent / 100m), 2, MidpointRounding.AwayFromZero)))
            .ToList();
    }

    public static decimal SumTax(IEnumerable<CalculatedLineTax> taxes) =>
        taxes.Sum(x => x.Amount);

    public static string? ValidateFiscalTaxAssignment(IEnumerable<TaxDefinition> taxes)
    {
        var fiscalCount = taxes.Count(x => !string.IsNullOrWhiteSpace(x.MorTaxCode));

        return fiscalCount > 1
            ? "A product can have at most one fiscal (MoR) tax assigned."
            : null;
    }

    public static (decimal PreTaxValue, decimal TaxAmount, string TaxCode, decimal TotalLineAmount) MapMorLineAmounts(
        decimal unitPrice,
        decimal quantity,
        IEnumerable<OrderLineTax> lineTaxes)
    {
        var taxes = lineTaxes.ToList();
        var fiscal = taxes.Where(x => !string.IsNullOrWhiteSpace(x.MorTaxCode)).ToList();
        var local = taxes.Where(x => string.IsNullOrWhiteSpace(x.MorTaxCode)).ToList();

        var basePreTax = unitPrice * quantity;
        var preTaxValue = basePreTax + local.Sum(x => x.Amount);
        var taxAmount = fiscal.Sum(x => x.Amount);
        var taxCode = fiscal.FirstOrDefault()?.MorTaxCode ?? "VAT0";

        return (preTaxValue, taxAmount, taxCode!, preTaxValue + taxAmount);
    }

    public static IReadOnlyList<TaxDefinition> CreateDefaultDefinitions(Guid organizationId, Guid? createdById = null)
    {
        var now = DateTime.UtcNow;

        return
        [
            new TaxDefinition
            {
                Id = Guid.NewGuid(),
                OrganizationId = organizationId,
                Name = "VAT 15%",
                Code = "VAT15",
                RatePercent = 15m,
                MorTaxCode = "VAT15",
                IsActive = true,
                SortOrder = 1,
                CreatedAt = now,
                UpdatedAt = now,
                CreatedById = createdById,
            },
            new TaxDefinition
            {
                Id = Guid.NewGuid(),
                OrganizationId = organizationId,
                Name = "Exempt",
                Code = "EXEMPT",
                RatePercent = 0m,
                MorTaxCode = "EXEMPT",
                IsActive = true,
                SortOrder = 2,
                CreatedAt = now,
                UpdatedAt = now,
                CreatedById = createdById,
            },
            new TaxDefinition
            {
                Id = Guid.NewGuid(),
                OrganizationId = organizationId,
                Name = "Zero-rated",
                Code = "VAT0",
                RatePercent = 0m,
                MorTaxCode = "VAT0",
                IsActive = true,
                SortOrder = 3,
                CreatedAt = now,
                UpdatedAt = now,
                CreatedById = createdById,
            },
        ];
    }
}

public static class AccessHelper
{
    public static bool CanManageOrgMenu(IReadOnlyList<string> roles) =>
        roles.Any(r => r is "Owner" or "OrgAdmin");

    public static bool CanManageBranchMenu(IReadOnlyList<string> roles) =>
        roles.Any(r => r is "Owner" or "OrgAdmin" or "BranchManager");

    public static bool CanManageOrgTaxes(IReadOnlyList<string> roles) =>
        roles.Any(r => r is "Owner" or "OrgAdmin");

    public static bool HasPermission(IReadOnlyList<string> permissions, string permission) =>
        permissions.Contains(permission, StringComparer.OrdinalIgnoreCase);
}
