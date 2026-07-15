using MposApi.Domain.Common;
using MposApi.Domain.Enums;

namespace MposApi.Domain.Entities;

public class FiscalInvoice : AuditableEntity
{
    public Guid OrderId { get; set; }

    public Order Order { get; set; } = null!;

    public Guid OrganizationId { get; set; }

    public Guid BranchId { get; set; }

    public InvoiceStatus Status { get; set; } = InvoiceStatus.Pending;

    public string? Irn { get; set; }

    public string? SignedQr { get; set; }

    public string? SignedInvoice { get; set; }

    public string? SalesReceiptRrn { get; set; }

    public string? SalesReceiptQr { get; set; }

    public string? DocumentNumber { get; set; }

    public string? MorDocumentType { get; set; } = "INV";

    public string? TransactionType { get; set; }

    public string? FailureReason { get; set; }

    public DateTime? SubmittedAt { get; set; }

    public DateTime? NotifiedAt { get; set; }

    public string? NotificationPhone { get; set; }

    public int RetryCount { get; set; }
}
