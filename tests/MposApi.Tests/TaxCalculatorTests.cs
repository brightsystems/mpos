using MposApi.Application.Common;
using MposApi.Domain.Entities;

namespace MposApi.Tests;

public class TaxCalculatorTests
{
    [Fact]
    public void CalculateLineTaxes_SumsRoundedRates()
    {
        var taxes = new[]
        {
            new AppliedTaxRate(Guid.NewGuid(), "VAT 15%", "VAT15", 15m, "VAT15"),
            new AppliedTaxRate(Guid.NewGuid(), "Service", "SVC10", 10m, null),
        };

        var result = TaxCalculator.CalculateLineTaxes(100m, taxes);

        Assert.Equal(2, result.Count);
        Assert.Equal(15m, result[0].Amount);
        Assert.Equal(10m, result[1].Amount);
        Assert.Equal(25m, TaxCalculator.SumTax(result));
    }

    [Fact]
    public void CalculateLineTaxes_RoundsAwayFromZero()
    {
        var taxes = new[]
        {
            new AppliedTaxRate(Guid.NewGuid(), "VAT 15%", "VAT15", 15m, "VAT15"),
        };

        // 33.33 * 0.15 = 4.9995 → 5.00 AwayFromZero
        var result = TaxCalculator.CalculateLineTaxes(33.33m, taxes);

        Assert.Equal(5.00m, result[0].Amount);
    }

    [Fact]
    public void ValidateFiscalTaxAssignment_RejectsMultipleMorCodes()
    {
        var taxes = new[]
        {
            new TaxDefinition
            {
                Id = Guid.NewGuid(),
                OrganizationId = Guid.NewGuid(),
                Name = "VAT",
                Code = "VAT15",
                RatePercent = 15,
                MorTaxCode = "VAT15",
            },
            new TaxDefinition
            {
                Id = Guid.NewGuid(),
                OrganizationId = Guid.NewGuid(),
                Name = "Exempt",
                Code = "EXEMPT",
                RatePercent = 0,
                MorTaxCode = "EXEMPT",
            },
        };

        var error = TaxCalculator.ValidateFiscalTaxAssignment(taxes);

        Assert.NotNull(error);
        Assert.Contains("at most one fiscal", error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ValidateFiscalTaxAssignment_AllowsOneFiscalPlusLocal()
    {
        var taxes = new[]
        {
            new TaxDefinition
            {
                Id = Guid.NewGuid(),
                OrganizationId = Guid.NewGuid(),
                Name = "VAT",
                Code = "VAT15",
                RatePercent = 15,
                MorTaxCode = "VAT15",
            },
            new TaxDefinition
            {
                Id = Guid.NewGuid(),
                OrganizationId = Guid.NewGuid(),
                Name = "Service",
                Code = "SVC",
                RatePercent = 10,
                MorTaxCode = null,
            },
        };

        Assert.Null(TaxCalculator.ValidateFiscalTaxAssignment(taxes));
    }

    [Fact]
    public void MapMorLineAmounts_FoldsLocalTaxesIntoPreTax()
    {
        var lineId = Guid.NewGuid();
        var taxes = new[]
        {
            new OrderLineTax
            {
                Id = Guid.NewGuid(),
                OrderLineId = lineId,
                Name = "VAT 15%",
                Code = "VAT15",
                RatePercent = 15,
                MorTaxCode = "VAT15",
                Amount = 15m,
            },
            new OrderLineTax
            {
                Id = Guid.NewGuid(),
                OrderLineId = lineId,
                Name = "Service",
                Code = "SVC",
                RatePercent = 10,
                MorTaxCode = null,
                Amount = 10m,
            },
        };

        var (preTax, taxAmount, taxCode, total) = TaxCalculator.MapMorLineAmounts(100m, 1m, taxes);

        Assert.Equal(110m, preTax); // base 100 + local 10
        Assert.Equal(15m, taxAmount);
        Assert.Equal("VAT15", taxCode);
        Assert.Equal(125m, total);
    }

    [Fact]
    public void MapMorLineAmounts_UsesVat0WhenNoFiscalTax()
    {
        var taxes = new[]
        {
            new OrderLineTax
            {
                Id = Guid.NewGuid(),
                OrderLineId = Guid.NewGuid(),
                Name = "Service",
                Code = "SVC",
                RatePercent = 10,
                MorTaxCode = null,
                Amount = 10m,
            },
        };

        var (preTax, taxAmount, taxCode, total) = TaxCalculator.MapMorLineAmounts(50m, 2m, taxes);

        Assert.Equal(110m, preTax); // 100 + 10 local
        Assert.Equal(0m, taxAmount);
        Assert.Equal("VAT0", taxCode);
        Assert.Equal(110m, total);
    }

    [Fact]
    public void CreateDefaultDefinitions_SeedsThreeTaxes()
    {
        var defaults = TaxCalculator.CreateDefaultDefinitions(Guid.NewGuid());

        Assert.Equal(3, defaults.Count);
        Assert.Contains(defaults, t => t.Code == "VAT15" && t.RatePercent == 15m);
        Assert.Contains(defaults, t => t.Code == "EXEMPT");
        Assert.Contains(defaults, t => t.Code == "VAT0");
    }
}
