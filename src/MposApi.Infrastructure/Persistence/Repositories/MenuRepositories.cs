using MposApi.Application.Abstractions.Persistence;
using MposApi.Domain.Entities;
using MposApi.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace MposApi.Infrastructure.Persistence.Repositories;

public sealed class MenuRepository(AppDbContext dbContext) : IMenuRepository
{
    public Task<MenuCategory?> GetCategoryByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.MenuCategories.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<IReadOnlyList<MenuCategory>> GetCategoriesAsync(Guid organizationId, Guid? branchId, CancellationToken cancellationToken = default)
    {
        var query = dbContext.MenuCategories
            .Where(x => x.OrganizationId == organizationId && x.IsActive);

        if (branchId.HasValue)
        {
            query = query.Where(x => x.BranchId == null || x.BranchId == branchId);
        }
        else
        {
            query = query.Where(x => x.BranchId == null);
        }

        return await query.OrderBy(x => x.SortOrder).ThenBy(x => x.Name).ToListAsync(cancellationToken);
    }

    public async Task AddCategoryAsync(MenuCategory category, CancellationToken cancellationToken = default) =>
        dbContext.MenuCategories.Add(category);

    public Task<MenuItem?> GetItemByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.MenuItems
            .Include(x => x.Category)
            .Include(x => x.Taxes)
            .ThenInclude(x => x.TaxDefinition)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<IReadOnlyList<MenuItem>> GetOrgAndBranchItemsAsync(Guid organizationId, Guid branchId, CancellationToken cancellationToken = default) =>
        await dbContext.MenuItems
            .Include(x => x.Category)
            .Include(x => x.Taxes)
            .ThenInclude(x => x.TaxDefinition)
            .Where(x => x.OrganizationId == organizationId && x.IsActive && (x.BranchId == null || x.BranchId == branchId))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<MenuItem>> GetItemsChangedSinceAsync(Guid organizationId, Guid branchId, DateTime since, CancellationToken cancellationToken = default) =>
        await dbContext.MenuItems
            .Include(x => x.Category)
            .Include(x => x.Taxes)
            .ThenInclude(x => x.TaxDefinition)
            .Where(x => x.OrganizationId == organizationId && (x.BranchId == null || x.BranchId == branchId) && x.UpdatedAt >= since)
            .ToListAsync(cancellationToken);

    public async Task AddItemAsync(MenuItem item, CancellationToken cancellationToken = default) =>
        dbContext.MenuItems.Add(item);

    public Task ReplaceItemTaxesAsync(
        MenuItem item,
        IReadOnlyList<TaxDefinition> taxes,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var existing = dbContext.MenuItemTaxes.Local
            .Where(x => x.MenuItemId == item.Id)
            .ToList();

        if (existing.Count == 0)
        {
            existing = dbContext.MenuItemTaxes.Where(x => x.MenuItemId == item.Id).ToList();
        }

        foreach (var link in existing)
        {
            dbContext.MenuItemTaxes.Remove(link);
        }

        item.Taxes.Clear();

        foreach (var tax in taxes)
        {
            var link = new MenuItemTax
            {
                Id = Guid.NewGuid(),
                MenuItemId = item.Id,
                TaxDefinitionId = tax.Id,
                TaxDefinition = tax,
                CreatedById = userId,
            };
            item.Taxes.Add(link);
            dbContext.MenuItemTaxes.Add(link);
        }

        return Task.CompletedTask;
    }

    public Task<BranchMenuOverride?> GetOverrideAsync(Guid branchId, Guid menuItemId, CancellationToken cancellationToken = default) =>
        dbContext.BranchMenuOverrides.FirstOrDefaultAsync(x => x.BranchId == branchId && x.MenuItemId == menuItemId, cancellationToken);

    public async Task<IReadOnlyList<BranchMenuOverride>> GetOverridesForBranchAsync(Guid branchId, CancellationToken cancellationToken = default) =>
        await dbContext.BranchMenuOverrides.Where(x => x.BranchId == branchId).ToListAsync(cancellationToken);

    public async Task AddOrUpdateOverrideAsync(BranchMenuOverride branchMenuOverride, CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.BranchMenuOverrides
            .FirstOrDefaultAsync(x => x.BranchId == branchMenuOverride.BranchId && x.MenuItemId == branchMenuOverride.MenuItemId, cancellationToken);

        if (existing is null)
        {
            dbContext.BranchMenuOverrides.Add(branchMenuOverride);
        }
        else
        {
            existing.PriceOverride = branchMenuOverride.PriceOverride;
            existing.IsAvailable = branchMenuOverride.IsAvailable;
            existing.SortOrderOverride = branchMenuOverride.SortOrderOverride;
            existing.UpdatedAt = branchMenuOverride.UpdatedAt;
        }
    }
}

public sealed class InventoryRepository(AppDbContext dbContext) : IInventoryRepository
{
    public Task<InventoryItem?> GetByBranchAndMenuItemAsync(Guid branchId, Guid menuItemId, CancellationToken cancellationToken = default) =>
        dbContext.InventoryItems
            .Include(x => x.MenuItem)
            .FirstOrDefaultAsync(x => x.BranchId == branchId && x.MenuItemId == menuItemId, cancellationToken);

    public Task<InventoryItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.InventoryItems
            .Include(x => x.MenuItem)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<IReadOnlyList<InventoryItem>> GetByBranchAsync(Guid branchId, CancellationToken cancellationToken = default) =>
        await dbContext.InventoryItems
            .Include(x => x.MenuItem)
            .Where(x => x.BranchId == branchId)
            .OrderBy(x => x.MenuItem.Name)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<InventoryItem>> GetChangedSinceAsync(Guid branchId, DateTime since, CancellationToken cancellationToken = default) =>
        await dbContext.InventoryItems
            .Include(x => x.MenuItem)
            .Where(x => x.BranchId == branchId && x.UpdatedAt >= since)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(InventoryItem item, CancellationToken cancellationToken = default) =>
        dbContext.InventoryItems.Add(item);

    public async Task AddAdjustmentAsync(InventoryAdjustment adjustment, CancellationToken cancellationToken = default) =>
        dbContext.InventoryAdjustments.Add(adjustment);
}

public sealed class OrderRepository(AppDbContext dbContext) : IOrderRepository
{
    public Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Orders
            .Include(x => x.Lines)
            .ThenInclude(x => x.Taxes)
            .Include(x => x.Lines)
            .ThenInclude(x => x.MenuItem)
            .Include(x => x.Payments)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<Order?> GetByClientOrderIdAsync(Guid branchId, string clientOrderId, CancellationToken cancellationToken = default) =>
        dbContext.Orders
            .Include(x => x.Lines)
            .ThenInclude(x => x.Taxes)
            .Include(x => x.Lines)
            .ThenInclude(x => x.MenuItem)
            .Include(x => x.Payments)
            .FirstOrDefaultAsync(x => x.BranchId == branchId && x.ClientOrderId == clientOrderId, cancellationToken);

    public Task<int> GetBranchOrderCountAsync(Guid branchId, CancellationToken cancellationToken = default) =>
        dbContext.Orders.CountAsync(x => x.BranchId == branchId, cancellationToken);

    public async Task<(IReadOnlyList<Order> Orders, int TotalCount, IReadOnlyDictionary<Guid, string> CreatorNames)> QueryByBranchAsync(
        Guid branchId,
        OrderStatus? status,
        Guid? createdById,
        DateTime? fromUtc,
        DateTime? toUtcExclusive,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Orders
            .AsNoTracking()
            .Include(x => x.Payments)
            .Where(x => x.BranchId == branchId);

        if (status.HasValue)
        {
            query = query.Where(x => x.Status == status.Value);
        }

        if (createdById.HasValue)
        {
            query = query.Where(x => x.CreatedById == createdById.Value);
        }

        if (fromUtc.HasValue)
        {
            query = query.Where(x => x.CreatedAt >= fromUtc.Value);
        }

        if (toUtcExclusive.HasValue)
        {
            query = query.Where(x => x.CreatedAt < toUtcExclusive.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var orders = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var creatorIds = orders
            .Where(o => o.CreatedById.HasValue)
            .Select(o => o.CreatedById!.Value)
            .Distinct()
            .ToList();

        Dictionary<Guid, string> creatorNames = [];
        if (creatorIds.Count > 0)
        {
            var users = await dbContext.Users
                .AsNoTracking()
                .Where(u => creatorIds.Contains(u.Id))
                .Select(u => new { u.Id, u.FullName, u.Phone })
                .ToListAsync(cancellationToken);

            creatorNames = users.ToDictionary(
                u => u.Id,
                u => string.IsNullOrWhiteSpace(u.FullName) ? u.Phone : u.FullName!);
        }

        return (orders, totalCount, creatorNames);
    }

    public async Task<(int OpenDrafts, int PaidTodayCount, decimal PaidTodayRevenue)> GetBranchSummaryAsync(
        Guid branchId,
        DateTime todayStartUtc,
        DateTime tomorrowStartUtc,
        CancellationToken cancellationToken = default)
    {
        var openDrafts = await dbContext.Orders.CountAsync(
            x => x.BranchId == branchId && x.Status == OrderStatus.Draft,
            cancellationToken);

        var paidToday = await dbContext.Orders
            .Where(x =>
                x.BranchId == branchId
                && x.Status == OrderStatus.Paid
                && x.UpdatedAt >= todayStartUtc
                && x.UpdatedAt < tomorrowStartUtc)
            .Select(x => x.TotalAmount)
            .ToListAsync(cancellationToken);

        return (openDrafts, paidToday.Count, paidToday.Sum());
    }

    public async Task<IReadOnlyList<Order>> GetOpenByBranchAsync(Guid branchId, CancellationToken cancellationToken = default)
    {
        var orders = await dbContext.Orders
            .Include(x => x.Lines)
            .ThenInclude(x => x.Taxes)
            .Include(x => x.Lines)
            .ThenInclude(x => x.MenuItem)
            .Include(x => x.Payments)
            .Where(x => x.BranchId == branchId && x.Status == OrderStatus.Draft)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);

        return orders
            .Where(o => o.Lines.Any(l => l.PaidQuantity < l.Quantity))
            .ToList();
    }

    public Task<int> CountOpenTicketsOnTableAsync(Guid branchId, string tableNumber, CancellationToken cancellationToken = default) =>
        dbContext.Orders.CountAsync(
            x => x.BranchId == branchId
                && x.Status == OrderStatus.Draft
                && x.TableNumber == tableNumber,
            cancellationToken);

    public async Task AddAsync(Order order, CancellationToken cancellationToken = default) =>
        dbContext.Orders.Add(order);

    public Task<OrderLine?> GetLineByIdAsync(Guid lineId, CancellationToken cancellationToken = default) =>
        dbContext.OrderLines
            .Include(x => x.Taxes)
            .Include(x => x.Order)
            .ThenInclude(o => o.Lines)
            .ThenInclude(l => l.Taxes)
            .Include(x => x.Order)
            .ThenInclude(o => o.Payments)
            .Include(x => x.MenuItem)
            .ThenInclude(m => m.Taxes)
            .ThenInclude(t => t.TaxDefinition)
            .FirstOrDefaultAsync(x => x.Id == lineId, cancellationToken);
}
