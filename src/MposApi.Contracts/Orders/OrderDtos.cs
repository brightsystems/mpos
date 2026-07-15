namespace MposApi.Contracts.Orders;

public sealed record CreateOrderRequest(
    string? ClientOrderId = null,
    string? TableNumber = null);

public sealed record AddOrderLineRequest(
    Guid MenuItemId,
    decimal Quantity);

public sealed record UpdateOrderLineRequest(
    decimal Quantity);

public sealed record UpdateOrderTableRequest(
    string? TableNumber);

public sealed record SetOrderCustomerRequest(
    string CustomerPhone,
    string? CustomerName = null,
    string? CustomerTin = null);

public sealed record PayCashRequest(
    decimal ReceivedAmount,
    string CustomerPhone,
    string? CustomerName = null,
    string? CustomerTin = null,
    Dictionary<string, int>? LineQuantities = null);

public sealed record OrderLineTaxResponse(
    Guid Id,
    string Name,
    string Code,
    decimal RatePercent,
    string? MorTaxCode,
    decimal Amount);

public sealed record OrderLineResponse(
    Guid Id,
    Guid MenuItemId,
    string Name,
    decimal UnitPrice,
    decimal Quantity,
    decimal PaidQuantity,
    decimal TaxAmount,
    decimal LineTotal,
    IReadOnlyList<OrderLineTaxResponse> Taxes,
    string? ImageUrl = null,
    decimal? StockOnHand = null,
    bool TrackInventory = false);

public sealed record PaymentResponse(
    Guid Id,
    string Method,
    string Status,
    decimal Amount,
    decimal? ReceivedAmount,
    decimal? ChangeAmount,
    DateTime? PaidAt);

public sealed record OrderResponse(
    Guid Id,
    Guid OrganizationId,
    Guid BranchId,
    string OrderNumber,
    string Status,
    string? CustomerPhone,
    string? CustomerName,
    string? CustomerTin,
    decimal Subtotal,
    decimal TaxAmount,
    decimal TotalAmount,
    IReadOnlyList<OrderLineResponse> Lines,
    IReadOnlyList<PaymentResponse> Payments,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    Guid? CreatedById = null,
    string? CreatedByName = null,
    string? TableNumber = null,
    string? TicketNumber = null);

public sealed record OrderListItemResponse(
    Guid Id,
    string OrderNumber,
    string Status,
    DateTime CreatedAt,
    Guid? CreatedById,
    string? CreatedByName,
    string? CustomerPhone,
    decimal TotalAmount,
    decimal PaidAmount,
    string PaymentStatus,
    IReadOnlyList<string> PaymentMethods,
    string? TableNumber = null,
    string? TicketNumber = null);

public sealed record OrderBranchSummaryResponse(
    int OpenDrafts,
    int PaidTodayCount,
    decimal PaidTodayRevenue);

public sealed record PagedOrdersResponse(
    IReadOnlyList<OrderListItemResponse> Items,
    int Page,
    int PageSize,
    int TotalCount,
    OrderBranchSummaryResponse? Summary = null);

public sealed record OrderSyncBatchRequest(
    IReadOnlyList<OfflineOrderRequest> Orders);

public sealed record OfflineOrderRequest(
    string ClientOrderId,
    Guid BranchId,
    string CustomerPhone,
    string? CustomerName,
    string? CustomerTin,
    decimal ReceivedAmount,
    IReadOnlyList<OfflineOrderLineRequest> Lines);

public sealed record OfflineOrderLineRequest(
    Guid MenuItemId,
    decimal Quantity);

public sealed record OrderSyncBatchResponse(
    IReadOnlyList<OrderSyncResult> Results);

public sealed record OrderSyncResult(
    string ClientOrderId,
    bool Success,
    Guid? OrderId,
    string? Error);
