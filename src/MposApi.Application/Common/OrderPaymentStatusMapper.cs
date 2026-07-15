using MposApi.Domain.Entities;
using MposApi.Domain.Enums;

namespace MposApi.Application.Common;

public static class OrderPaymentStatusMapper
{
    public static decimal PaidAmount(IEnumerable<Payment> payments) =>
        payments.Where(p => p.Status == Domain.Enums.PaymentStatus.Completed).Sum(p => p.Amount);

    public static string DerivePaymentStatus(Order order)
    {
        if (order.Status == OrderStatus.Paid)
        {
            return "Paid";
        }

        if (order.Payments.Any(p => p.Status == Domain.Enums.PaymentStatus.Pending))
        {
            return "Pending";
        }

        var paid = PaidAmount(order.Payments);
        if (paid >= order.TotalAmount && order.TotalAmount > 0)
        {
            return "Paid";
        }

        return "Unpaid";
    }

    public static IReadOnlyList<string> PaymentMethods(IEnumerable<Payment> payments) =>
        payments
            .Select(p => p.Method.ToString())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
            .ToList();
}
