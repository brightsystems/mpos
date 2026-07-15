using MposApi.Domain.Common;

namespace MposApi.Domain.Entities;

public class ChapaWebhookEvent : AuditableEntity
{
    public required string EventId { get; set; }

    public required string TxRef { get; set; }

    public required string Status { get; set; }

    public string? RawPayload { get; set; }

    public bool Processed { get; set; }

    public DateTime? ProcessedAt { get; set; }
}
