using MposApi.Application.Abstractions.Persistence;
using MposApi.Application.Common;
using MposApi.Contracts.Menu;
using MposApi.Contracts.Taxes;
using MposApi.Domain.Entities;

namespace MposApi.Application.Services;

public sealed class MenuService(
    IOrganizationRepository organizationRepository,
    IBranchRepository branchRepository,
    IMenuRepository menuRepository,
    IInventoryRepository inventoryRepository,
    ITaxRepository taxRepository,
    IUnitOfWork unitOfWork) : Abstractions.IMenuService
{
    public async Task<Result<MenuCategoryResponse>> CreateOrgCategoryAsync(
        Guid userId,
        IReadOnlyList<string> roles,
        Guid organizationId,
        CreateMenuCategoryRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!AccessHelper.CanManageOrgMenu(roles))
        {
            return Result<MenuCategoryResponse>.Failure("Insufficient permissions.");
        }

        if (!await organizationRepository.UserHasAccessAsync(userId, organizationId, cancellationToken))
        {
            return Result<MenuCategoryResponse>.Failure("Organization not found or access denied.");
        }

        var category = new MenuCategory
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            Name = request.Name.Trim(),
            SortOrder = request.SortOrder,
            CreatedById = userId,
        };

        await menuRepository.AddCategoryAsync(category, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<MenuCategoryResponse>.Success(MapCategory(category));
    }

    public async Task<Result<MenuCategoryResponse>> CreateBranchCategoryAsync(
        Guid userId,
        IReadOnlyList<string> roles,
        Guid branchId,
        CreateMenuCategoryRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!AccessHelper.CanManageBranchMenu(roles))
        {
            return Result<MenuCategoryResponse>.Failure("Insufficient permissions.");
        }

        var branch = await branchRepository.GetByIdAsync(branchId, cancellationToken);

        if (branch is null || !await branchRepository.UserHasAccessAsync(userId, branchId, cancellationToken))
        {
            return Result<MenuCategoryResponse>.Failure("Branch not found or access denied.");
        }

        var category = new MenuCategory
        {
            Id = Guid.NewGuid(),
            OrganizationId = branch.OrganizationId,
            BranchId = branchId,
            Name = request.Name.Trim(),
            SortOrder = request.SortOrder,
            CreatedById = userId,
        };

        await menuRepository.AddCategoryAsync(category, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<MenuCategoryResponse>.Success(MapCategory(category));
    }

    public async Task<Result<IReadOnlyList<MenuCategoryResponse>>> GetCategoriesAsync(
        Guid userId,
        Guid organizationId,
        Guid? branchId,
        CancellationToken cancellationToken = default)
    {
        if (!await organizationRepository.UserHasReadAccessAsync(userId, organizationId, cancellationToken))
        {
            return Result<IReadOnlyList<MenuCategoryResponse>>.Failure("Organization not found or access denied.");
        }

        var categories = await menuRepository.GetCategoriesAsync(organizationId, branchId, cancellationToken);

        return Result<IReadOnlyList<MenuCategoryResponse>>.Success(categories.Select(MapCategory).ToList());
    }

    public async Task<Result<IReadOnlyList<MenuCategoryResponse>>> GetBranchCategoriesAsync(
        Guid userId,
        Guid branchId,
        CancellationToken cancellationToken = default)
    {
        var branch = await branchRepository.GetByIdAsync(branchId, cancellationToken);

        if (branch is null || !await branchRepository.UserHasAccessAsync(userId, branchId, cancellationToken))
        {
            return Result<IReadOnlyList<MenuCategoryResponse>>.Failure("Branch not found or access denied.");
        }

        return await GetCategoriesAsync(userId, branch.OrganizationId, branchId, cancellationToken);
    }

    public async Task<Result<MenuItemResponse>> CreateOrgItemAsync(
        Guid userId,
        IReadOnlyList<string> roles,
        Guid organizationId,
        CreateMenuItemRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!AccessHelper.CanManageOrgMenu(roles))
        {
            return Result<MenuItemResponse>.Failure("Insufficient permissions.");
        }

        if (!await organizationRepository.UserHasAccessAsync(userId, organizationId, cancellationToken))
        {
            return Result<MenuItemResponse>.Failure("Organization not found or access denied.");
        }

        return await CreateItemInternalAsync(userId, organizationId, null, request, cancellationToken);
    }

    public async Task<Result<MenuItemResponse>> CreateBranchItemAsync(
        Guid userId,
        IReadOnlyList<string> roles,
        Guid branchId,
        CreateMenuItemRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!AccessHelper.CanManageBranchMenu(roles))
        {
            return Result<MenuItemResponse>.Failure("Insufficient permissions.");
        }

        var branch = await branchRepository.GetByIdAsync(branchId, cancellationToken);

        if (branch is null || !await branchRepository.UserHasAccessAsync(userId, branchId, cancellationToken))
        {
            return Result<MenuItemResponse>.Failure("Branch not found or access denied.");
        }

        return await CreateItemInternalAsync(userId, branch.OrganizationId, branchId, request, cancellationToken);
    }

    public async Task<Result<MenuItemResponse>> UpdateItemAsync(
        Guid userId,
        IReadOnlyList<string> roles,
        Guid itemId,
        UpdateMenuItemRequest request,
        CancellationToken cancellationToken = default)
    {
        var item = await menuRepository.GetItemByIdAsync(itemId, cancellationToken);

        if (item is null)
        {
            return Result<MenuItemResponse>.Failure("Menu item not found.");
        }

        // Org-catalog items (BranchId null) are owned by Owner/OrgAdmin for create,
        // but BranchManagers must be able to update them for day-to-day branch ops
        // (dev seed and single-branch shops use org-wide items).
        if (!AccessHelper.CanManageBranchMenu(roles))
        {
            return Result<MenuItemResponse>.Failure("Insufficient permissions.");
        }

        if (!await organizationRepository.UserHasReadAccessAsync(userId, item.OrganizationId, cancellationToken))
        {
            return Result<MenuItemResponse>.Failure("Menu item not found or access denied.");
        }

        if (item.BranchId is not null
            && !await branchRepository.UserHasAccessAsync(userId, item.BranchId.Value, cancellationToken))
        {
            return Result<MenuItemResponse>.Failure("Menu item not found or access denied.");
        }

        var category = await menuRepository.GetCategoryByIdAsync(request.CategoryId, cancellationToken);

        if (category is null || category.OrganizationId != item.OrganizationId)
        {
            return Result<MenuItemResponse>.Failure("Invalid category.");
        }

        var taxResult = await ResolveTaxesAsync(item.OrganizationId, request.TaxIds, cancellationToken);

        if (!taxResult.IsSuccess)
        {
            return Result<MenuItemResponse>.Failure(taxResult.Error ?? "Invalid taxes.");
        }

        item.CategoryId = request.CategoryId;
        item.Name = request.Name.Trim();
        item.Price = request.Price;
        item.Description = request.Description?.Trim();
        item.Sku = request.Sku?.Trim();
        item.ImageUrl = request.ImageUrl?.Trim();
        item.TrackInventory = request.TrackInventory;
        item.IsActive = request.IsActive;
        item.UpdatedAt = DateTime.UtcNow;

        await menuRepository.ReplaceItemTaxesAsync(item, taxResult.Value!, userId, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<MenuItemResponse>.Success(MapItem(item));
    }

    public async Task<Result<BranchMenuOverrideResponse>> UpsertBranchOverrideAsync(
        Guid userId,
        IReadOnlyList<string> roles,
        Guid branchId,
        Guid menuItemId,
        UpsertBranchMenuOverrideRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!AccessHelper.CanManageBranchMenu(roles))
        {
            return Result<BranchMenuOverrideResponse>.Failure("Insufficient permissions.");
        }

        var branch = await branchRepository.GetByIdAsync(branchId, cancellationToken);

        if (branch is null || !await branchRepository.UserHasAccessAsync(userId, branchId, cancellationToken))
        {
            return Result<BranchMenuOverrideResponse>.Failure("Branch not found or access denied.");
        }

        var item = await menuRepository.GetItemByIdAsync(menuItemId, cancellationToken);

        if (item is null || item.OrganizationId != branch.OrganizationId || item.BranchId is not null)
        {
            return Result<BranchMenuOverrideResponse>.Failure("Only org-wide menu items can be overridden.");
        }

        var existing = await menuRepository.GetOverrideAsync(branchId, menuItemId, cancellationToken);

        if (existing is null)
        {
            existing = new BranchMenuOverride
            {
                Id = Guid.NewGuid(),
                BranchId = branchId,
                MenuItemId = menuItemId,
                CreatedById = userId,
            };
        }

        existing.PriceOverride = request.PriceOverride;
        existing.IsAvailable = request.IsAvailable;
        existing.SortOrderOverride = request.SortOrderOverride;
        existing.UpdatedAt = DateTime.UtcNow;

        await menuRepository.AddOrUpdateOverrideAsync(existing, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<BranchMenuOverrideResponse>.Success(new BranchMenuOverrideResponse(
            existing.Id,
            existing.BranchId,
            existing.MenuItemId,
            existing.PriceOverride,
            existing.IsAvailable,
            existing.SortOrderOverride));
    }

    public async Task<Result<BranchMenuSyncResponse>> GetBranchMenuAsync(
        Guid userId,
        Guid branchId,
        DateTime? since,
        CancellationToken cancellationToken = default)
    {
        var branch = await branchRepository.GetByIdAsync(branchId, cancellationToken);

        if (branch is null || !await branchRepository.UserHasAccessAsync(userId, branchId, cancellationToken))
        {
            return Result<BranchMenuSyncResponse>.Failure("Branch not found or access denied.");
        }

        var items = since.HasValue
            ? await menuRepository.GetItemsChangedSinceAsync(branch.OrganizationId, branchId, since.Value, cancellationToken)
            : await menuRepository.GetOrgAndBranchItemsAsync(branch.OrganizationId, branchId, cancellationToken);

        var overrides = await menuRepository.GetOverridesForBranchAsync(branchId, cancellationToken);
        var overrideMap = overrides.ToDictionary(x => x.MenuItemId);
        var inventory = await inventoryRepository.GetByBranchAsync(branchId, cancellationToken);
        var inventoryMap = inventory.ToDictionary(x => x.MenuItemId);

        var responseItems = new List<BranchMenuItemResponse>();

        foreach (var item in items.Where(x => x.IsActive))
        {
            overrideMap.TryGetValue(item.Id, out var branchOverride);

            if (branchOverride?.IsAvailable == false)
            {
                continue;
            }

            inventoryMap.TryGetValue(item.Id, out var stock);

            var price = branchOverride?.PriceOverride ?? item.Price;

            responseItems.Add(new BranchMenuItemResponse(
                item.Id,
                item.CategoryId,
                item.Category.Name,
                item.Name,
                item.Description,
                price,
                item.Sku,
                item.ImageUrl,
                MapTaxes(item),
                item.TrackInventory,
                stock?.QuantityOnHand,
                item.BranchId.HasValue,
                branchOverride?.IsAvailable ?? true,
                branchOverride?.SortOrderOverride ?? item.Category.SortOrder,
                item.UpdatedAt));
        }

        return Result<BranchMenuSyncResponse>.Success(new BranchMenuSyncResponse(
            responseItems.OrderBy(x => x.SortOrder).ThenBy(x => x.Name).ToList(),
            DateTime.UtcNow));
    }

    private async Task<Result<MenuItemResponse>> CreateItemInternalAsync(
        Guid userId,
        Guid organizationId,
        Guid? branchId,
        CreateMenuItemRequest request,
        CancellationToken cancellationToken)
    {
        var category = await menuRepository.GetCategoryByIdAsync(request.CategoryId, cancellationToken);

        if (category is null || category.OrganizationId != organizationId)
        {
            return Result<MenuItemResponse>.Failure("Invalid category.");
        }

        if (branchId.HasValue && category.BranchId != branchId)
        {
            return Result<MenuItemResponse>.Failure("Category must belong to the same branch.");
        }

        if (!branchId.HasValue && category.BranchId.HasValue)
        {
            return Result<MenuItemResponse>.Failure("Org items must use org categories.");
        }

        var taxResult = await ResolveTaxesAsync(organizationId, request.TaxIds ?? [], cancellationToken);

        if (!taxResult.IsSuccess)
        {
            return Result<MenuItemResponse>.Failure(taxResult.Error ?? "Invalid taxes.");
        }

        var item = new MenuItem
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            BranchId = branchId,
            CategoryId = request.CategoryId,
            Name = request.Name.Trim(),
            Description = request.Description?.Trim(),
            Price = request.Price,
            Sku = request.Sku?.Trim(),
            ImageUrl = request.ImageUrl?.Trim(),
            TrackInventory = request.TrackInventory,
            CreatedById = userId,
        };

        await menuRepository.AddItemAsync(item, cancellationToken);
        await menuRepository.ReplaceItemTaxesAsync(item, taxResult.Value!, userId, cancellationToken);

        if (request.TrackInventory && branchId.HasValue && request.InitialStock > 0)
        {
            await inventoryRepository.AddAsync(new InventoryItem
            {
                Id = Guid.NewGuid(),
                BranchId = branchId.Value,
                MenuItemId = item.Id,
                QuantityOnHand = request.InitialStock,
                CreatedById = userId,
            }, cancellationToken);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        item.Category = category;

        return Result<MenuItemResponse>.Success(MapItem(item));
    }

    private async Task<Result<IReadOnlyList<TaxDefinition>>> ResolveTaxesAsync(
        Guid organizationId,
        IReadOnlyList<Guid> taxIds,
        CancellationToken cancellationToken)
    {
        var distinctIds = taxIds.Distinct().ToList();
        var taxes = await taxRepository.GetByIdsAsync(organizationId, distinctIds, cancellationToken);

        if (taxes.Count != distinctIds.Count)
        {
            return Result<IReadOnlyList<TaxDefinition>>.Failure("One or more taxes were not found or are inactive.");
        }

        var fiscalError = TaxCalculator.ValidateFiscalTaxAssignment(taxes);

        if (fiscalError is not null)
        {
            return Result<IReadOnlyList<TaxDefinition>>.Failure(fiscalError);
        }

        return Result<IReadOnlyList<TaxDefinition>>.Success(taxes);
    }

    private static MenuCategoryResponse MapCategory(MenuCategory category) =>
        new(category.Id, category.OrganizationId, category.BranchId, category.Name, category.SortOrder, category.IsActive, category.UpdatedAt);

    private static MenuItemResponse MapItem(MenuItem item) =>
        new(
            item.Id,
            item.OrganizationId,
            item.BranchId,
            item.CategoryId,
            item.Name,
            item.Description,
            item.Price,
            item.Sku,
            item.ImageUrl,
            MapTaxes(item),
            item.TrackInventory,
            item.IsActive,
            item.UpdatedAt);

    private static IReadOnlyList<MenuItemTaxDto> MapTaxes(MenuItem item) =>
        item.Taxes
            .Where(x => x.TaxDefinition is not null && x.TaxDefinition.IsActive)
            .OrderBy(x => x.TaxDefinition.SortOrder)
            .ThenBy(x => x.TaxDefinition.Name)
            .Select(x => new MenuItemTaxDto(
                x.TaxDefinition.Id,
                x.TaxDefinition.Name,
                x.TaxDefinition.Code,
                x.TaxDefinition.RatePercent,
                x.TaxDefinition.MorTaxCode))
            .ToList();
}
