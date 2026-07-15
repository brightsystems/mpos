namespace MposApi.Contracts.Menu;

public sealed record CreateMenuCategoryRequest(
    string Name,
    int SortOrder = 0);

public sealed record UpdateMenuCategoryRequest(
    string Name,
    int SortOrder,
    bool IsActive);

public sealed record MenuCategoryResponse(
    Guid Id,
    Guid OrganizationId,
    Guid? BranchId,
    string Name,
    int SortOrder,
    bool IsActive,
    DateTime UpdatedAt);

public sealed record CreateMenuItemRequest(
    Guid CategoryId,
    string Name,
    decimal Price,
    string? Description = null,
    string? Sku = null,
    string? ImageUrl = null,
    IReadOnlyList<Guid>? TaxIds = null,
    bool TrackInventory = false,
    decimal InitialStock = 0);

public sealed record UpdateMenuItemRequest(
    Guid CategoryId,
    string Name,
    decimal Price,
    string? Description,
    string? Sku,
    string? ImageUrl,
    IReadOnlyList<Guid> TaxIds,
    bool TrackInventory,
    bool IsActive);

public sealed record MenuItemResponse(
    Guid Id,
    Guid OrganizationId,
    Guid? BranchId,
    Guid CategoryId,
    string Name,
    string? Description,
    decimal Price,
    string? Sku,
    string? ImageUrl,
    IReadOnlyList<Taxes.MenuItemTaxDto> Taxes,
    bool TrackInventory,
    bool IsActive,
    DateTime UpdatedAt);

public sealed record UpsertBranchMenuOverrideRequest(
    decimal? PriceOverride,
    bool? IsAvailable,
    int? SortOrderOverride);

public sealed record BranchMenuOverrideResponse(
    Guid Id,
    Guid BranchId,
    Guid MenuItemId,
    decimal? PriceOverride,
    bool? IsAvailable,
    int? SortOrderOverride);

public sealed record BranchMenuItemResponse(
    Guid Id,
    Guid CategoryId,
    string CategoryName,
    string Name,
    string? Description,
    decimal Price,
    string? Sku,
    string? ImageUrl,
    IReadOnlyList<Taxes.MenuItemTaxDto> Taxes,
    bool TrackInventory,
    decimal? StockOnHand,
    bool IsBranchSpecific,
    bool IsAvailable,
    int SortOrder,
    DateTime UpdatedAt);

public sealed record BranchMenuSyncResponse(
    IReadOnlyList<BranchMenuItemResponse> Items,
    DateTime SyncedAt);
