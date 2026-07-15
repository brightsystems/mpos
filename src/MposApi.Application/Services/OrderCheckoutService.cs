using MposApi.Application.Abstractions.Persistence;
using MposApi.Application.Common;
using MposApi.Domain.Entities;
using MposApi.Domain.Enums;

namespace MposApi.Application.Services;

public interface IOrderCheckoutService
{
    Task<Result> CompletePaidOrderAsync(Order order, Payment payment, Guid userId, CancellationToken cancellationToken = default);

    Task<Result> ValidateOrderForPaymentAsync(Order order, string customerPhone, CancellationToken cancellationToken = default);
}

public sealed class OrderCheckoutService(
    IInventoryRepository inventoryRepository,
    IUnitOfWork unitOfWork) : IOrderCheckoutService
{
    public Task<Result> ValidateOrderForPaymentAsync(Order order, string customerPhone, CancellationToken cancellationToken = default)
    {
        if (order.Status != OrderStatus.Draft)
        {
            return Task.FromResult(Result.Failure("Order is not in draft status."));
        }

        if (order.Lines.Count == 0)
        {
            return Task.FromResult(Result.Failure("Order has no line items."));
        }

        if (!order.Lines.Any(l => l.PaidQuantity < l.Quantity))
        {
            return Task.FromResult(Result.Failure("Order has no unpaid items."));
        }

        if (string.IsNullOrWhiteSpace(customerPhone))
        {
            return Task.FromResult(Result.Failure("Customer phone is required."));
        }

        return Task.FromResult(Result.Success());
    }

    public async Task<Result> CompletePaidOrderAsync(
        Order order,
        Payment payment,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        foreach (var line in order.Lines)
        {
            line.PaidQuantity = line.Quantity;

            if (!line.MenuItem.TrackInventory)
            {
                continue;
            }

            var inventory = await inventoryRepository.GetByBranchAndMenuItemAsync(order.BranchId, line.MenuItemId, cancellationToken);

            if (inventory is null || inventory.QuantityOnHand < line.Quantity)
            {
                return Result.Failure($"Insufficient stock for {line.Name}.");
            }

            inventory.QuantityOnHand -= line.Quantity;
            inventory.UpdatedAt = DateTime.UtcNow;
        }

        order.Status = OrderStatus.Paid;
        order.UpdatedAt = DateTime.UtcNow;

        if (!order.Payments.Any(p => p.Id == payment.Id))
        {
            order.Payments.Add(payment);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
