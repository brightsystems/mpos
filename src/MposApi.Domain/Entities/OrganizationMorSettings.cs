using MposApi.Domain.Common;

namespace MposApi.Domain.Entities;

public class OrganizationMorSettings : AuditableEntity
{
    public Guid OrganizationId { get; set; }

    public Organization Organization { get; set; } = null!;

    public string? MorClientId { get; set; }

    public string? MorClientSecret { get; set; }

    public string? MorApiKey { get; set; }

    public required string SellerLegalName { get; set; }

    public required string SellerEmail { get; set; }

    public required string SellerPhone { get; set; }

    public required string SellerRegion { get; set; }

    public required string SellerWoreda { get; set; }

    public required string SellerVatNumber { get; set; }

    public required string SystemNumber { get; set; }

    public string SystemType { get; set; } = "POS";

    public long DocumentNumber { get; set; } = 1;

    public long InvoiceCounter { get; set; } = 1;

    public string? PreviousIrn { get; set; }

    public string? MorBaseUrl { get; set; }
}
