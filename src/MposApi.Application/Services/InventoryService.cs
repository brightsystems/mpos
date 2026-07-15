using MposApi.Application.Abstractions.Persistence;
using MposApi.Application.Common;
using MposApi.Contracts.Inventory;
using MposApi.Domain.Entities;

namespace MposApi.Application.Services;

public sealed class InventoryService(
    IBranchRepository branchRepository,
    IInventoryRepository inventoryRepository,
    IUnitOfWork unitOfWork) : Abstractions.IInventoryService
{
    public async Task<Result<IReadOnlyList<InventoryItemResponse>>> GetByBranchAsync(
        Guid userId,
        Guid branchId,
        CancellationToken cancellationToken = default)
    {
        if (!await branchRepository.UserHasAccessAsync(userId, branchId, cancellationToken))
        {
            return Result<IReadOnlyList<InventoryItemResponse>>.Failure("Branch not found or access denied.");
        }

        var items = await inventoryRepository.GetByBranchAsync(branchId, cancellationToken);

        return Result<IReadOnlyList<InventoryItemResponse>>.Success(items.Select(Map).ToList());
    }

    public async Task<Result<InventoryItemResponse>> AdjustAsync(
        Guid userId,
        IReadOnlyList<string> roles,
        Guid inventoryItemId,
        AdjustInventoryRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!AccessHelper.CanManageBranchMenu(roles))
        {
            return Result<InventoryItemResponse>.Failure("Insufficient permissions.");
        }

        var item = await inventoryRepository.GetByIdAsync(inventoryItemId, cancellationToken);

        if (item is null)
        {
            return Result<InventoryItemResponse>.Failure("Inventory item not found.");
        }

        if (!await branchRepository.UserHasAccessAsync(userId, item.BranchId, cancellationToken))
        {
            return Result<InventoryItemResponse>.Failure("Access denied.");
        }

        item.QuantityOnHand += request.QuantityChange;

        if (item.QuantityOnHand < 0)
        {
            return Result<InventoryItemResponse>.Failure("Insufficient stock for adjustment.");
        }

        item.UpdatedAt = DateTime.UtcNow;

        await inventoryRepository.AddAdjustmentAsync(new InventoryAdjustment
        {
            Id = Guid.NewGuid(),
            InventoryItemId = item.Id,
            QuantityChange = request.QuantityChange,
            QuantityAfter = item.QuantityOnHand,
            Reason = request.Reason.Trim(),
            CreatedById = userId,
        }, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<InventoryItemResponse>.Success(Map(item));
    }

    public async Task<Result<InventorySyncResponse>> SyncAsync(
        Guid userId,
        Guid branchId,
        DateTime? since,
        CancellationToken cancellationToken = default)
    {
        if (!await branchRepository.UserHasAccessAsync(userId, branchId, cancellationToken))
        {
            return Result<InventorySyncResponse>.Failure("Branch not found or access denied.");
        }

        var items = since.HasValue
            ? await inventoryRepository.GetChangedSinceAsync(branchId, since.Value, cancellationToken)
            : await inventoryRepository.GetByBranchAsync(branchId, cancellationToken);

        return Result<InventorySyncResponse>.Success(new InventorySyncResponse(
            items.Select(Map).ToList(),
            DateTime.UtcNow));
    }

    private static InventoryItemResponse Map(InventoryItem item)
    {
        var available = item.QuantityOnHand - item.ReservedQty;

        return new InventoryItemResponse(
            item.Id,
            item.BranchId,
            item.MenuItemId,
            item.MenuItem.Name,
            item.QuantityOnHand,
            item.ReservedQty,
            available,
            item.LowStockThreshold,
            available <= item.LowStockThreshold,
            item.UpdatedAt);
    }
}
