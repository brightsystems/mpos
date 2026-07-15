using MposApi.Domain.Common;
using MposApi.Domain.Enums;

namespace MposApi.Domain.Entities;

public class Payment : AuditableEntity
{
    public Guid OrderId { get; set; }

    public Order Order { get; set; } = null!;

    public PaymentMethod Method { get; set; }

    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

    public decimal Amount { get; set; }

    public decimal? ReceivedAmount { get; set; }

    public decimal? ChangeAmount { get; set; }

    public string? ChapaTxRef { get; set; }

    public string? ChapaCheckoutUrl { get; set; }

    public string? ChapaReference { get; set; }

    public string? TelebirrOutTradeNo { get; set; }

    public string? TelebirrPrepayId { get; set; }

    public string? TelebirrCheckoutUrl { get; set; }

    public DateTime? PaidAt { get; set; }

    public PaymentSettlement? Settlement { get; set; }
}
