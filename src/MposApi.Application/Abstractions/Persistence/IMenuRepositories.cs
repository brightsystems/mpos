using MposApi.Domain.Entities;
using MposApi.Domain.Enums;

namespace MposApi.Application.Abstractions.Persistence;

public interface IMenuRepository
{
    Task<MenuCategory?> GetCategoryByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MenuCategory>> GetCategoriesAsync(Guid organizationId, Guid? branchId, CancellationToken cancellationToken = default);

    Task AddCategoryAsync(MenuCategory category, CancellationToken cancellationToken = default);

    Task<MenuItem?> GetItemByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MenuItem>> GetOrgAndBranchItemsAsync(Guid organizationId, Guid branchId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MenuItem>> GetItemsChangedSinceAsync(Guid organizationId, Guid branchId, DateTime since, CancellationToken cancellationToken = default);

    Task AddItemAsync(MenuItem item, CancellationToken cancellationToken = default);

    Task ReplaceItemTaxesAsync(MenuItem item, IReadOnlyList<TaxDefinition> taxes, Guid userId, CancellationToken cancellationToken = default);

    Task<BranchMenuOverride?> GetOverrideAsync(Guid branchId, Guid menuItemId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BranchMenuOverride>> GetOverridesForBranchAsync(Guid branchId, CancellationToken cancellationToken = default);

    Task AddOrUpdateOverrideAsync(BranchMenuOverride branchMenuOverride, CancellationToken cancellationToken = default);
}

public interface IInventoryRepository
{
    Task<InventoryItem?> GetByBranchAndMenuItemAsync(Guid branchId, Guid menuItemId, CancellationToken cancellationToken = default);

    Task<InventoryItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<InventoryItem>> GetByBranchAsync(Guid branchId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<InventoryItem>> GetChangedSinceAsync(Guid branchId, DateTime since, CancellationToken cancellationToken = default);

    Task AddAsync(InventoryItem item, CancellationToken cancellationToken = default);

    Task AddAdjustmentAsync(InventoryAdjustment adjustment, CancellationToken cancellationToken = default);
}

public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Order?> GetByClientOrderIdAsync(Guid branchId, string clientOrderId, CancellationToken cancellationToken = default);

    Task<int> GetBranchOrderCountAsync(Guid branchId, CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<Order> Orders, int TotalCount, IReadOnlyDictionary<Guid, string> CreatorNames)> QueryByBranchAsync(
        Guid branchId,
        OrderStatus? status,
        Guid? createdById,
        DateTime? fromUtc,
        DateTime? toUtcExclusive,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<(int OpenDrafts, int PaidTodayCount, decimal PaidTodayRevenue)> GetBranchSummaryAsync(
        Guid branchId,
        DateTime todayStartUtc,
        DateTime tomorrowStartUtc,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Order>> GetOpenByBranchAsync(Guid branchId, CancellationToken cancellationToken = default);

    Task<int> CountOpenTicketsOnTableAsync(Guid branchId, string tableNumber, CancellationToken cancellationToken = default);

    Task AddAsync(Order order, CancellationToken cancellationToken = default);

    Task<OrderLine?> GetLineByIdAsync(Guid lineId, CancellationToken cancellationToken = default);
}
