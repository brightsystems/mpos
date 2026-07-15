using MposApi.Application.Abstractions.Persistence;
using MposApi.Application.Common;
using MposApi.Contracts.Constants;
using MposApi.Contracts.Orders;
using MposApi.Domain.Entities;
using MposApi.Domain.Enums;

namespace MposApi.Application.Services;

public sealed class OrderService(
    IBranchRepository branchRepository,
    IMenuRepository menuRepository,
    IOrderRepository orderRepository,
    IOrderCheckoutService orderCheckoutService,
    IFiscalInvoiceService fiscalInvoiceService,
    IPaymentSettingsService paymentSettingsService,
    IUnitOfWork unitOfWork) : Abstractions.IOrderService
{
    public async Task<Result<OrderResponse>> CreateDraftAsync(
        Guid userId,
        Guid branchId,
        CreateOrderRequest request,
        CancellationToken cancellationToken = default)
    {
        var branch = await branchRepository.GetByIdAsync(branchId, cancellationToken);

        if (branch is null || !await branchRepository.UserHasAccessAsync(userId, branchId, cancellationToken))
        {
            return Result<OrderResponse>.Failure("Branch not found or access denied.");
        }

        if (!string.IsNullOrWhiteSpace(request.ClientOrderId))
        {
            var existing = await orderRepository.GetByClientOrderIdAsync(branchId, request.ClientOrderId, cancellationToken);

            if (existing is not null)
            {
                return Result<OrderResponse>.Success(MapOrder(existing));
            }
        }

        var count = await orderRepository.GetBranchOrderCountAsync(branchId, cancellationToken);
        var tableNumber = string.IsNullOrWhiteSpace(request.TableNumber) ? "Walk-in" : request.TableNumber.Trim();
        var openOnTable = await orderRepository.CountOpenTicketsOnTableAsync(branchId, tableNumber, cancellationToken);

        var order = new Order
        {
            Id = Guid.NewGuid(),
            OrganizationId = branch.OrganizationId,
            BranchId = branchId,
            OrderNumber = $"ORD-{branchId.ToString()[..8].ToUpperInvariant()}-{(count + 1):D4}",
            Status = OrderStatus.Draft,
            ClientOrderId = request.ClientOrderId,
            TableNumber = tableNumber,
            TicketNumber = $"T{openOnTable + 1}",
            CreatedById = userId,
        };

        await orderRepository.AddAsync(order, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<OrderResponse>.Success(MapOrder(order));
    }

    public async Task<Result<OrderResponse>> GetByIdAsync(Guid userId, Guid orderId, CancellationToken cancellationToken = default)
    {
        var order = await orderRepository.GetByIdAsync(orderId, cancellationToken);

        if (order is null || !await branchRepository.UserHasAccessAsync(userId, order.BranchId, cancellationToken))
        {
            return Result<OrderResponse>.Failure("Order not found or access denied.");
        }

        return Result<OrderResponse>.Success(MapOrder(order));
    }

    public async Task<Result<IReadOnlyList<OrderResponse>>> ListOpenByBranchAsync(
        Guid userId,
        IReadOnlyList<string> permissions,
        Guid branchId,
        CancellationToken cancellationToken = default)
    {
        if (!AccessHelper.HasPermission(permissions, Permissions.OrdersView)
            && !AccessHelper.HasPermission(permissions, "orders:create"))
        {
            return Result<IReadOnlyList<OrderResponse>>.Failure("Insufficient permissions to view open orders.");
        }

        if (!await branchRepository.UserHasAccessAsync(userId, branchId, cancellationToken))
        {
            return Result<IReadOnlyList<OrderResponse>>.Failure("Branch not found or access denied.");
        }

        var orders = await orderRepository.GetOpenByBranchAsync(branchId, cancellationToken);
        return Result<IReadOnlyList<OrderResponse>>.Success(orders.Select(MapOrder).ToList());
    }

    public async Task<Result<PagedOrdersResponse>> ListByBranchAsync(
        Guid userId,
        IReadOnlyList<string> permissions,
        Guid branchId,
        string? status,
        Guid? createdById,
        DateTime? fromUtc,
        DateTime? toUtc,
        int page,
        int pageSize,
        bool includeSummary,
        CancellationToken cancellationToken = default)
    {
        if (!AccessHelper.HasPermission(permissions, Permissions.OrdersView))
        {
            return Result<PagedOrdersResponse>.Failure("Insufficient permissions to view orders.");
        }

        if (!await branchRepository.UserHasAccessAsync(userId, branchId, cancellationToken))
        {
            return Result<PagedOrdersResponse>.Failure("Branch not found or access denied.");
        }

        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 or > 100 ? 25 : pageSize;

        OrderStatus? parsedStatus = null;
        if (!string.IsNullOrWhiteSpace(status) && !string.Equals(status, "all", StringComparison.OrdinalIgnoreCase))
        {
            if (!Enum.TryParse<OrderStatus>(status, true, out var statusValue))
            {
                return Result<PagedOrdersResponse>.Failure("Invalid status filter. Use Draft, Paid, Cancelled, Confirmed, or all.");
            }

            parsedStatus = statusValue;
        }

        DateTime? toExclusive = toUtc?.Date.AddDays(1);
        DateTime? fromInclusive = fromUtc?.Date;

        var (orders, totalCount, creatorNames) = await orderRepository.QueryByBranchAsync(
            branchId,
            parsedStatus,
            createdById,
            fromInclusive,
            toExclusive,
            page,
            pageSize,
            cancellationToken);

        OrderBranchSummaryResponse? summary = null;
        if (includeSummary)
        {
            var todayStart = DateTime.UtcNow.Date;
            var (openDrafts, paidTodayCount, paidTodayRevenue) = await orderRepository.GetBranchSummaryAsync(
                branchId,
                todayStart,
                todayStart.AddDays(1),
                cancellationToken);
            summary = new OrderBranchSummaryResponse(openDrafts, paidTodayCount, paidTodayRevenue);
        }

        var items = orders.Select(order =>
        {
            string? creatorName = null;
            if (order.CreatedById.HasValue)
            {
                creatorNames.TryGetValue(order.CreatedById.Value, out creatorName);
            }

            return new OrderListItemResponse(
                order.Id,
                order.OrderNumber,
                order.Status.ToString(),
                order.CreatedAt,
                order.CreatedById,
                creatorName,
                order.CustomerPhone,
                order.TotalAmount,
                OrderPaymentStatusMapper.PaidAmount(order.Payments),
                OrderPaymentStatusMapper.DerivePaymentStatus(order),
                OrderPaymentStatusMapper.PaymentMethods(order.Payments),
                order.TableNumber,
                order.TicketNumber);
        }).ToList();

        return Result<PagedOrdersResponse>.Success(new PagedOrdersResponse(items, page, pageSize, totalCount, summary));
    }

    public async Task<Result<OrderResponse>> AddLineAsync(
        Guid userId,
        Guid orderId,
        AddOrderLineRequest request,
        CancellationToken cancellationToken = default)
    {
        var order = await orderRepository.GetByIdAsync(orderId, cancellationToken);

        if (order is null || !await branchRepository.UserHasAccessAsync(userId, order.BranchId, cancellationToken))
        {
            return Result<OrderResponse>.Failure("Order not found or access denied.");
        }

        if (order.Status != OrderStatus.Draft)
        {
            return Result<OrderResponse>.Failure("Only draft orders can be modified.");
        }

        if (request.Quantity <= 0)
        {
            return Result<OrderResponse>.Failure("Quantity must be greater than zero.");
        }

        var resolved = await ResolveMenuItemAsync(order.BranchId, request.MenuItemId, cancellationToken);

        if (resolved is null)
        {
            return Result<OrderResponse>.Failure("Menu item not available at this branch.");
        }

        var (item, price) = resolved.Value;
        var lineSubtotal = price * request.Quantity;
        var appliedRates = GetActiveTaxRates(item);
        var calculatedTaxes = TaxCalculator.CalculateLineTaxes(lineSubtotal, appliedRates);
        var tax = TaxCalculator.SumTax(calculatedTaxes);

        var line = new OrderLine
        {
            Id = Guid.NewGuid(),
            OrderId = order.Id,
            MenuItemId = item.Id,
            Name = item.Name,
            UnitPrice = price,
            Quantity = request.Quantity,
            TaxAmount = tax,
            LineTotal = lineSubtotal + tax,
            CreatedById = userId,
        };

        ApplyTaxSnapshots(line, calculatedTaxes, userId);
        order.Lines.Add(line);

        RecalculateOrderTotals(order);
        order.UpdatedAt = DateTime.UtcNow;

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<OrderResponse>.Success(MapOrder(order));
    }

    public async Task<Result<OrderResponse>> UpdateLineAsync(
        Guid userId,
        Guid lineId,
        UpdateOrderLineRequest request,
        CancellationToken cancellationToken = default)
    {
        var line = await orderRepository.GetLineByIdAsync(lineId, cancellationToken);

        if (line is null)
        {
            return Result<OrderResponse>.Failure("Order line not found.");
        }

        var order = line.Order;

        if (!await branchRepository.UserHasAccessAsync(userId, order.BranchId, cancellationToken))
        {
            return Result<OrderResponse>.Failure("Access denied.");
        }

        if (order.Status != OrderStatus.Draft)
        {
            return Result<OrderResponse>.Failure("Only draft orders can be modified.");
        }

        if (request.Quantity > 0 && request.Quantity < line.PaidQuantity)
        {
            return Result<OrderResponse>.Failure("Quantity cannot be less than the already paid quantity.");
        }

        if (request.Quantity <= 0)
        {
            if (line.PaidQuantity > 0)
            {
                return Result<OrderResponse>.Failure("Cannot remove a line that already has payments.");
            }

            order.Lines.Remove(line);
        }
        else
        {
            var menuItem = await menuRepository.GetItemByIdAsync(line.MenuItemId, cancellationToken);
            var appliedRates = menuItem is null ? [] : GetActiveTaxRates(menuItem);
            var lineSubtotal = line.UnitPrice * request.Quantity;
            var calculatedTaxes = TaxCalculator.CalculateLineTaxes(lineSubtotal, appliedRates);

            line.Quantity = request.Quantity;
            line.TaxAmount = TaxCalculator.SumTax(calculatedTaxes);
            line.LineTotal = lineSubtotal + line.TaxAmount;
            line.UpdatedAt = DateTime.UtcNow;
            ApplyTaxSnapshots(line, calculatedTaxes, userId);
        }

        RecalculateOrderTotals(order);
        order.UpdatedAt = DateTime.UtcNow;

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<OrderResponse>.Success(MapOrder(order));
    }

    public async Task<Result<OrderResponse>> RemoveLineAsync(
        Guid userId,
        Guid lineId,
        CancellationToken cancellationToken = default) =>
        await UpdateLineAsync(userId, lineId, new UpdateOrderLineRequest(0), cancellationToken);

    public async Task<Result<OrderResponse>> UpdateTableAsync(
        Guid userId,
        Guid orderId,
        UpdateOrderTableRequest request,
        CancellationToken cancellationToken = default)
    {
        var order = await orderRepository.GetByIdAsync(orderId, cancellationToken);

        if (order is null || !await branchRepository.UserHasAccessAsync(userId, order.BranchId, cancellationToken))
        {
            return Result<OrderResponse>.Failure("Order not found or access denied.");
        }

        if (order.Status != OrderStatus.Draft)
        {
            return Result<OrderResponse>.Failure("Only draft orders can change tables.");
        }

        var tableNumber = string.IsNullOrWhiteSpace(request.TableNumber) ? "Walk-in" : request.TableNumber.Trim();
        if (!string.Equals(order.TableNumber, tableNumber, StringComparison.OrdinalIgnoreCase))
        {
            var openOnTable = await orderRepository.CountOpenTicketsOnTableAsync(order.BranchId, tableNumber, cancellationToken);
            order.TableNumber = tableNumber;
            order.TicketNumber = $"T{openOnTable + 1}";
            order.UpdatedAt = DateTime.UtcNow;
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return Result<OrderResponse>.Success(MapOrder(order));
    }

    public async Task<Result<OrderResponse>> PayCashAsync(
        Guid userId,
        IReadOnlyList<string> permissions,
        Guid orderId,
        PayCashRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!AccessHelper.HasPermission(permissions, Permissions.OrdersPayCash))
        {
            return Result<OrderResponse>.Failure("Cash payments are not allowed for your role.");
        }

        var order = await orderRepository.GetByIdAsync(orderId, cancellationToken);

        if (order is null || !await branchRepository.UserHasAccessAsync(userId, order.BranchId, cancellationToken))
        {
            return Result<OrderResponse>.Failure("Order not found or access denied.");
        }

        var paymentSettings = await paymentSettingsService.GetOrCreateAsync(order.OrganizationId, cancellationToken);
        var cashBlock = PaymentSettingsService.RefuseCashIfDisabled(paymentSettings);
        if (cashBlock is not null)
        {
            return Result<OrderResponse>.Failure(cashBlock);
        }

        var validation = await orderCheckoutService.ValidateOrderForPaymentAsync(order, request.CustomerPhone, cancellationToken);

        if (!validation.IsSuccess)
        {
            return Result<OrderResponse>.Failure(validation.Error ?? "Invalid order.");
        }

        var allocation = ResolveCashAllocation(order, request.LineQuantities);
        if (!allocation.IsSuccess)
        {
            return Result<OrderResponse>.Failure(allocation.Error ?? "Invalid payment selection.");
        }

        var amountDue = allocation.AmountDue;
        if (amountDue <= 0)
        {
            return Result<OrderResponse>.Failure("Nothing left to pay on this order.");
        }

        if (request.ReceivedAmount < amountDue)
        {
            return Result<OrderResponse>.Failure("Received amount is less than the amount due.");
        }

        order.CustomerPhone = PhoneNormalizer.Normalize(request.CustomerPhone);
        order.CustomerName = request.CustomerName?.Trim();
        order.CustomerTin = request.CustomerTin?.Trim();

        foreach (var (line, payQty) in allocation.LinePayments)
        {
            line.PaidQuantity += payQty;
        }

        var payment = new Payment
        {
            Id = Guid.NewGuid(),
            OrderId = order.Id,
            Method = PaymentMethod.Cash,
            Status = PaymentStatus.Completed,
            Amount = amountDue,
            ReceivedAmount = request.ReceivedAmount,
            ChangeAmount = request.ReceivedAmount - amountDue,
            PaidAt = DateTime.UtcNow,
            CreatedById = userId,
        };

        var fullyPaid = order.Lines.All(l => l.PaidQuantity >= l.Quantity);

        if (fullyPaid)
        {
            var complete = await orderCheckoutService.CompletePaidOrderAsync(order, payment, userId, cancellationToken);

            if (!complete.IsSuccess)
            {
                return Result<OrderResponse>.Failure(complete.Error ?? "Checkout failed.");
            }

            _ = Task.Run(async () =>
            {
                try
                {
                    await fiscalInvoiceService.SubmitForOrderAsync(order.Id, CancellationToken.None);
                }
                catch
                {
                    // Fiscal submission retried by background job
                }
            }, cancellationToken);
        }
        else
        {
            order.Payments.Add(payment);
            order.UpdatedAt = DateTime.UtcNow;
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return Result<OrderResponse>.Success(MapOrder(order));
    }

    private sealed record CashAllocation(bool IsSuccess, string? Error, decimal AmountDue, IReadOnlyList<(OrderLine Line, decimal PayQty)> LinePayments)
    {
        public static CashAllocation Failure(string error) => new(false, error, 0, []);

        public static CashAllocation Ok(decimal amountDue, IReadOnlyList<(OrderLine Line, decimal PayQty)> linePayments) =>
            new(true, null, amountDue, linePayments);
    }

    private static CashAllocation ResolveCashAllocation(Order order, Dictionary<string, int>? lineQuantities)
    {
        var payments = new List<(OrderLine Line, decimal PayQty)>();
        decimal amountDue = 0;

        if (lineQuantities is null || lineQuantities.Count == 0)
        {
            foreach (var line in order.Lines)
            {
                var remaining = line.Quantity - line.PaidQuantity;
                if (remaining <= 0)
                {
                    continue;
                }

                payments.Add((line, remaining));
                amountDue += UnitInclusivePrice(line) * remaining;
            }

            return CashAllocation.Ok(decimal.Round(amountDue, 2, MidpointRounding.AwayFromZero), payments);
        }

        foreach (var (rawLineId, qty) in lineQuantities)
        {
            if (qty <= 0)
            {
                continue;
            }

            if (!Guid.TryParse(rawLineId, out var lineId))
            {
                return CashAllocation.Failure($"Invalid line id '{rawLineId}'.");
            }

            var line = order.Lines.FirstOrDefault(l => l.Id == lineId);
            if (line is null)
            {
                return CashAllocation.Failure("One or more selected lines were not found on the order.");
            }

            var remaining = line.Quantity - line.PaidQuantity;
            if (qty > remaining)
            {
                return CashAllocation.Failure($"Cannot pay more than remaining quantity for {line.Name}.");
            }

            payments.Add((line, qty));
            amountDue += UnitInclusivePrice(line) * qty;
        }

        if (payments.Count == 0)
        {
            return CashAllocation.Failure("Select at least one line quantity to pay.");
        }

        return CashAllocation.Ok(decimal.Round(amountDue, 2, MidpointRounding.AwayFromZero), payments);
    }

    private static decimal UnitInclusivePrice(OrderLine line) =>
        line.Quantity <= 0 ? 0 : line.LineTotal / line.Quantity;

    public async Task<Result<OrderSyncBatchResponse>> SyncOfflineBatchAsync(
        Guid userId,
        IReadOnlyList<string> permissions,
        OrderSyncBatchRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!AccessHelper.HasPermission(permissions, Permissions.OrdersPayCash))
        {
            return Result<OrderSyncBatchResponse>.Failure("Insufficient permissions for offline sync.");
        }

        var results = new List<OrderSyncResult>();

        foreach (var offlineOrder in request.Orders)
        {
            var existing = await orderRepository.GetByClientOrderIdAsync(offlineOrder.BranchId, offlineOrder.ClientOrderId, cancellationToken);

            if (existing is not null)
            {
                results.Add(new OrderSyncResult(offlineOrder.ClientOrderId, true, existing.Id, null));
                continue;
            }

            var draftResult = await CreateDraftAsync(userId, offlineOrder.BranchId, new CreateOrderRequest(offlineOrder.ClientOrderId), cancellationToken);

            if (!draftResult.IsSuccess || draftResult.Value is null)
            {
                results.Add(new OrderSyncResult(offlineOrder.ClientOrderId, false, null, draftResult.Error));
                continue;
            }

            var orderId = draftResult.Value.Id;
            var lineFailed = false;
            string? lineError = null;

            foreach (var line in offlineOrder.Lines)
            {
                var lineResult = await AddLineAsync(userId, orderId, new AddOrderLineRequest(line.MenuItemId, line.Quantity), cancellationToken);

                if (!lineResult.IsSuccess)
                {
                    lineFailed = true;
                    lineError = lineResult.Error;
                    break;
                }
            }

            if (lineFailed)
            {
                results.Add(new OrderSyncResult(offlineOrder.ClientOrderId, false, null, lineError));
                continue;
            }

            var payResult = await PayCashAsync(
                userId,
                permissions,
                orderId,
                new PayCashRequest(
                    offlineOrder.ReceivedAmount,
                    offlineOrder.CustomerPhone,
                    offlineOrder.CustomerName,
                    offlineOrder.CustomerTin),
                cancellationToken);

            results.Add(payResult.IsSuccess
                ? new OrderSyncResult(offlineOrder.ClientOrderId, true, orderId, null)
                : new OrderSyncResult(offlineOrder.ClientOrderId, false, null, payResult.Error));
        }

        return Result<OrderSyncBatchResponse>.Success(new OrderSyncBatchResponse(results));
    }

    private async Task<(MenuItem Item, decimal Price)?> ResolveMenuItemAsync(
        Guid branchId,
        Guid menuItemId,
        CancellationToken cancellationToken)
    {
        var branch = await branchRepository.GetByIdAsync(branchId, cancellationToken);

        if (branch is null)
        {
            return null;
        }

        var item = await menuRepository.GetItemByIdAsync(menuItemId, cancellationToken);

        if (item is null || !item.IsActive || item.OrganizationId != branch.OrganizationId)
        {
            return null;
        }

        if (item.BranchId.HasValue && item.BranchId != branchId)
        {
            return null;
        }

        var branchOverride = await menuRepository.GetOverrideAsync(branchId, menuItemId, cancellationToken);

        if (branchOverride?.IsAvailable == false)
        {
            return null;
        }

        return (item, branchOverride?.PriceOverride ?? item.Price);
    }

    private static IReadOnlyList<AppliedTaxRate> GetActiveTaxRates(MenuItem item) =>
        item.Taxes
            .Where(x => x.TaxDefinition is { IsActive: true })
            .OrderBy(x => x.TaxDefinition.SortOrder)
            .ThenBy(x => x.TaxDefinition.Name)
            .Select(x => new AppliedTaxRate(
                x.TaxDefinition.Id,
                x.TaxDefinition.Name,
                x.TaxDefinition.Code,
                x.TaxDefinition.RatePercent,
                x.TaxDefinition.MorTaxCode))
            .ToList();

    private static void ApplyTaxSnapshots(OrderLine line, IReadOnlyList<CalculatedLineTax> taxes, Guid userId)
    {
        line.Taxes.Clear();

        foreach (var tax in taxes)
        {
            line.Taxes.Add(new OrderLineTax
            {
                Id = Guid.NewGuid(),
                OrderLineId = line.Id,
                TaxDefinitionId = tax.TaxDefinitionId,
                Name = tax.Name,
                Code = tax.Code,
                RatePercent = tax.RatePercent,
                MorTaxCode = tax.MorTaxCode,
                Amount = tax.Amount,
                CreatedById = userId,
            });
        }
    }

    private static void RecalculateOrderTotals(Order order)
    {
        order.Subtotal = order.Lines.Sum(x => x.UnitPrice * x.Quantity);
        order.TaxAmount = order.Lines.Sum(x => x.TaxAmount);
        order.TotalAmount = order.Lines.Sum(x => x.LineTotal);
    }

    private static OrderResponse MapOrder(Order order) =>
        new(
            order.Id,
            order.OrganizationId,
            order.BranchId,
            order.OrderNumber,
            order.Status.ToString(),
            order.CustomerPhone,
            order.CustomerName,
            order.CustomerTin,
            order.Subtotal,
            order.TaxAmount,
            order.TotalAmount,
            order.Lines.Select(x => new OrderLineResponse(
                x.Id,
                x.MenuItemId,
                x.Name,
                x.UnitPrice,
                x.Quantity,
                x.PaidQuantity,
                x.TaxAmount,
                x.LineTotal,
                x.Taxes.Select(t => new OrderLineTaxResponse(
                    t.Id,
                    t.Name,
                    t.Code,
                    t.RatePercent,
                    t.MorTaxCode,
                    t.Amount)).ToList(),
                ImageUrl: x.MenuItem?.ImageUrl,
                StockOnHand: null,
                TrackInventory: x.MenuItem?.TrackInventory ?? false)).ToList(),
            order.Payments.Select(x => new PaymentResponse(
                x.Id,
                x.Method.ToString(),
                x.Status.ToString(),
                x.Amount,
                x.ReceivedAmount,
                x.ChangeAmount,
                x.PaidAt)).ToList(),
            order.CreatedAt,
            order.UpdatedAt,
            order.CreatedById,
            null,
            order.TableNumber,
            order.TicketNumber);
}
