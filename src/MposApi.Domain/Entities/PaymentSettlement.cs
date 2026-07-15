using MposApi.Domain.Common;
using MposApi.Domain.Enums;

namespace MposApi.Domain.Entities;

public class PaymentSettlement : AuditableEntity
{
    public Guid PaymentId { get; set; }

    public Payment Payment { get; set; } = null!;

    public Guid OrganizationId { get; set; }

    public decimal GrossAmount { get; set; }

    public decimal PlatformFeeAmount { get; set; }

    public decimal NetMerchantAmount { get; set; }

    public SettlementTargetType SettlementTarget { get; set; }

    public Guid SettlementTargetId { get; set; }

    public string? BankAccountSnapshot { get; set; }

    public PayoutStatus PayoutStatus { get; set; } = PayoutStatus.Pending;

    public string? PayoutReference { get; set; }

    public DateTime? PayoutScheduledAt { get; set; }

    public DateTime? PayoutCompletedAt { get; set; }
}
