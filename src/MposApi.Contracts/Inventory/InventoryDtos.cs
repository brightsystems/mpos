namespace MposApi.Contracts.Inventory;

public sealed record InventoryItemResponse(
    Guid Id,
    Guid BranchId,
    Guid MenuItemId,
    string MenuItemName,
    decimal QuantityOnHand,
    decimal ReservedQty,
    decimal AvailableQty,
    decimal LowStockThreshold,
    bool IsLowStock,
    DateTime UpdatedAt);

public sealed record AdjustInventoryRequest(
    decimal QuantityChange,
    string Reason);

public sealed record InventorySyncResponse(
    IReadOnlyList<InventoryItemResponse> Items,
    DateTime SyncedAt);
