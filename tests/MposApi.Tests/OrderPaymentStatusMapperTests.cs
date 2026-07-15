using MposApi.Application.Common;
using MposApi.Domain.Entities;
using MposApi.Domain.Enums;

namespace MposApi.Tests;

public class OrderPaymentStatusMapperTests
{
    [Fact]
    public void PaymentStatus_ReturnsPaid_WhenOrderPaid()
    {
        var order = new Order
        {
            OrderNumber = "O-1",
            Status = OrderStatus.Paid,
            TotalAmount = 100m,
            Payments =
            [
                new Payment
                {
                    Id = Guid.NewGuid(),
                    OrderId = Guid.NewGuid(),
                    Method = PaymentMethod.Cash,
                    Status = PaymentStatus.Completed,
                    Amount = 100m,
                },
            ],
        };

        Assert.Equal("Paid", OrderPaymentStatusMapper.DerivePaymentStatus(order));
        Assert.Equal(100m, OrderPaymentStatusMapper.PaidAmount(order.Payments));
    }

    [Fact]
    public void PaymentStatus_ReturnsPending_WhenGatewayPending()
    {
        var order = new Order
        {
            OrderNumber = "O-2",
            Status = OrderStatus.Draft,
            TotalAmount = 80m,
            Payments =
            [
                new Payment
                {
                    Id = Guid.NewGuid(),
                    OrderId = Guid.NewGuid(),
                    Method = PaymentMethod.Chapa,
                    Status = PaymentStatus.Pending,
                    Amount = 80m,
                },
            ],
        };

        Assert.Equal("Pending", OrderPaymentStatusMapper.DerivePaymentStatus(order));
        Assert.Equal(0m, OrderPaymentStatusMapper.PaidAmount(order.Payments));
        Assert.Equal(["Chapa"], OrderPaymentStatusMapper.PaymentMethods(order.Payments));
    }

    [Fact]
    public void PaymentStatus_ReturnsUnpaid_ForDraftWithoutPayments()
    {
        var order = new Order
        {
            OrderNumber = "O-3",
            Status = OrderStatus.Draft,
            TotalAmount = 50m,
        };

        Assert.Equal("Unpaid", OrderPaymentStatusMapper.DerivePaymentStatus(order));
        Assert.Equal(0m, OrderPaymentStatusMapper.PaidAmount(order.Payments));
    }
}
