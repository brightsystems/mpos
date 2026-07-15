using MposApi.Application.Common;
using MposApi.Contracts.Auth;

namespace MposApi.Application.Abstractions;

public interface IAuthService
{
    Task<Result<OtpRequestResponseDto>> RequestOtpAsync(OtpRequestDto request, CancellationToken cancellationToken = default);

    Task<Result<AuthTokensResponseDto>> VerifyOtpAsync(OtpVerifyRequestDto request, CancellationToken cancellationToken = default);

    Task<Result<AuthTokensResponseDto>> RefreshTokenAsync(RefreshTokenRequestDto request, CancellationToken cancellationToken = default);

    Task<Result> RevokeSessionAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken = default);

    Task<Result> RevokeAllSessionsAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<SessionResponseDto>>> GetSessionsAsync(Guid userId, string? currentSessionId, CancellationToken cancellationToken = default);

    Task<Result<ImpersonationResponseDto>> ImpersonateAsync(Guid adminUserId, ImpersonateRequestDto request, string? ipAddress, CancellationToken cancellationToken = default);

    Task<Result<AuthTokensResponseDto>> ShiftLoginAsync(ShiftLoginRequestDto request, CancellationToken cancellationToken = default);
}

public interface IOrganizationService
{
    Task<Result<Contracts.Organizations.OrganizationResponse>> CreateAsync(Guid userId, Contracts.Organizations.CreateOrganizationRequest request, CancellationToken cancellationToken = default);

    Task<Result<Contracts.Organizations.OrganizationResponse>> GetByIdAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<Contracts.Organizations.OrganizationResponse>>> GetMyOrganizationsAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<Result<Contracts.Organizations.OrganizationResponse>> UpdateAsync(Guid userId, Guid organizationId, Contracts.Organizations.UpdateOrganizationRequest request, CancellationToken cancellationToken = default);

    Task<Result<Contracts.Organizations.BankAccountResponse>> UpsertBankAccountAsync(Guid userId, Guid organizationId, Contracts.Organizations.UpsertOrganizationBankAccountRequest request, CancellationToken cancellationToken = default);

    Task<Result<Contracts.Organizations.BankAccountResponse?>> GetBankAccountAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default);
}

public interface IBranchService
{
    Task<Result<Contracts.Branches.BranchResponse>> CreateAsync(Guid userId, Guid organizationId, Contracts.Branches.CreateBranchRequest request, CancellationToken cancellationToken = default);

    Task<Result<Contracts.Branches.BranchResponse>> GetByIdAsync(Guid userId, Guid branchId, CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<Contracts.Branches.BranchResponse>>> GetByOrganizationAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken = default);

    Task<Result<Contracts.Branches.BranchResponse>> UpdateAsync(Guid userId, Guid branchId, Contracts.Branches.UpdateBranchRequest request, CancellationToken cancellationToken = default);

    Task<Result<Contracts.Organizations.BankAccountResponse>> UpsertBankAccountAsync(Guid userId, Guid branchId, Contracts.Branches.UpsertBranchBankAccountRequest request, CancellationToken cancellationToken = default);
}

public interface IMemberService
{
    Task<Result<Contracts.Members.MemberResponse>> AssignOrganizationMemberAsync(Guid userId, Guid organizationId, Contracts.Members.AssignOrganizationMemberRequest request, CancellationToken cancellationToken = default);

    Task<Result<Contracts.Members.MemberResponse>> AssignBranchMemberAsync(Guid userId, Guid branchId, Contracts.Members.AssignBranchMemberRequest request, CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<Contracts.Members.MemberResponse>>> GetBranchMembersAsync(Guid userId, Guid branchId, CancellationToken cancellationToken = default);

    Task<Result<ShiftQrResponseDto>> GenerateShiftQrAsync(Guid userId, Guid branchId, Guid memberUserId, CancellationToken cancellationToken = default);
}

public interface IMenuService
{
    Task<Result<Contracts.Menu.MenuCategoryResponse>> CreateOrgCategoryAsync(Guid userId, IReadOnlyList<string> roles, Guid organizationId, Contracts.Menu.CreateMenuCategoryRequest request, CancellationToken cancellationToken = default);

    Task<Result<Contracts.Menu.MenuCategoryResponse>> CreateBranchCategoryAsync(Guid userId, IReadOnlyList<string> roles, Guid branchId, Contracts.Menu.CreateMenuCategoryRequest request, CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<Contracts.Menu.MenuCategoryResponse>>> GetCategoriesAsync(Guid userId, Guid organizationId, Guid? branchId, CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<Contracts.Menu.MenuCategoryResponse>>> GetBranchCategoriesAsync(Guid userId, Guid branchId, CancellationToken cancellationToken = default);

    Task<Result<Contracts.Menu.MenuItemResponse>> CreateOrgItemAsync(Guid userId, IReadOnlyList<string> roles, Guid organizationId, Contracts.Menu.CreateMenuItemRequest request, CancellationToken cancellationToken = default);

    Task<Result<Contracts.Menu.MenuItemResponse>> CreateBranchItemAsync(Guid userId, IReadOnlyList<string> roles, Guid branchId, Contracts.Menu.CreateMenuItemRequest request, CancellationToken cancellationToken = default);

    Task<Result<Contracts.Menu.MenuItemResponse>> UpdateItemAsync(Guid userId, IReadOnlyList<string> roles, Guid itemId, Contracts.Menu.UpdateMenuItemRequest request, CancellationToken cancellationToken = default);

    Task<Result<Contracts.Menu.BranchMenuOverrideResponse>> UpsertBranchOverrideAsync(Guid userId, IReadOnlyList<string> roles, Guid branchId, Guid menuItemId, Contracts.Menu.UpsertBranchMenuOverrideRequest request, CancellationToken cancellationToken = default);

    Task<Result<Contracts.Menu.BranchMenuSyncResponse>> GetBranchMenuAsync(Guid userId, Guid branchId, DateTime? since, CancellationToken cancellationToken = default);
}

public interface IInventoryService
{
    Task<Result<IReadOnlyList<Contracts.Inventory.InventoryItemResponse>>> GetByBranchAsync(Guid userId, Guid branchId, CancellationToken cancellationToken = default);

    Task<Result<Contracts.Inventory.InventoryItemResponse>> AdjustAsync(Guid userId, IReadOnlyList<string> roles, Guid inventoryItemId, Contracts.Inventory.AdjustInventoryRequest request, CancellationToken cancellationToken = default);

    Task<Result<Contracts.Inventory.InventorySyncResponse>> SyncAsync(Guid userId, Guid branchId, DateTime? since, CancellationToken cancellationToken = default);
}

public interface IOrderService
{
    Task<Result<Contracts.Orders.OrderResponse>> CreateDraftAsync(Guid userId, Guid branchId, Contracts.Orders.CreateOrderRequest request, CancellationToken cancellationToken = default);

    Task<Result<Contracts.Orders.OrderResponse>> GetByIdAsync(Guid userId, Guid orderId, CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<Contracts.Orders.OrderResponse>>> ListOpenByBranchAsync(
        Guid userId,
        IReadOnlyList<string> permissions,
        Guid branchId,
        CancellationToken cancellationToken = default);

    Task<Result<Contracts.Orders.PagedOrdersResponse>> ListByBranchAsync(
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
        CancellationToken cancellationToken = default);

    Task<Result<Contracts.Orders.OrderResponse>> AddLineAsync(Guid userId, Guid orderId, Contracts.Orders.AddOrderLineRequest request, CancellationToken cancellationToken = default);

    Task<Result<Contracts.Orders.OrderResponse>> UpdateLineAsync(Guid userId, Guid lineId, Contracts.Orders.UpdateOrderLineRequest request, CancellationToken cancellationToken = default);

    Task<Result<Contracts.Orders.OrderResponse>> RemoveLineAsync(Guid userId, Guid lineId, CancellationToken cancellationToken = default);

    Task<Result<Contracts.Orders.OrderResponse>> UpdateTableAsync(
        Guid userId,
        Guid orderId,
        Contracts.Orders.UpdateOrderTableRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<Contracts.Orders.OrderResponse>> PayCashAsync(Guid userId, IReadOnlyList<string> permissions, Guid orderId, Contracts.Orders.PayCashRequest request, CancellationToken cancellationToken = default);

    Task<Result<Contracts.Orders.OrderSyncBatchResponse>> SyncOfflineBatchAsync(Guid userId, IReadOnlyList<string> permissions, Contracts.Orders.OrderSyncBatchRequest request, CancellationToken cancellationToken = default);
}
