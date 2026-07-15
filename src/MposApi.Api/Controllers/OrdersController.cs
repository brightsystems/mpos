using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MposApi.Api.Extensions;
using MposApi.Application.Abstractions;
using MposApi.Contracts.Orders;

namespace MposApi.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/v1")]
public sealed class OrdersController(
    IOrderService orderService,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpGet("branches/{branchId:guid}/orders/open")]
    public async Task<IResult> ListOpen(
        Guid branchId,
        CancellationToken cancellationToken) =>
        (await orderService.ListOpenByBranchAsync(
            currentUser.UserId,
            currentUser.Permissions,
            branchId,
            cancellationToken)).ToHttpResult();

    [HttpGet("branches/{branchId:guid}/orders")]
    public async Task<IResult> ListByBranch(
        Guid branchId,
        [FromQuery] string? status,
        [FromQuery] Guid? createdById,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        [FromQuery] bool includeSummary = false,
        CancellationToken cancellationToken = default) =>
        (await orderService.ListByBranchAsync(
            currentUser.UserId,
            currentUser.Permissions,
            branchId,
            status,
            createdById,
            from,
            to,
            page,
            pageSize,
            includeSummary,
            cancellationToken)).ToHttpResult();

    [HttpPost("branches/{branchId:guid}/orders")]
    public async Task<IResult> CreateDraft(
        Guid branchId,
        [FromBody] CreateOrderRequest request,
        CancellationToken cancellationToken) =>
        (await orderService.CreateDraftAsync(currentUser.UserId, branchId, request, cancellationToken)).ToHttpResult();

    [HttpGet("orders/{orderId:guid}")]
    public async Task<IResult> GetById(Guid orderId, CancellationToken cancellationToken) =>
        (await orderService.GetByIdAsync(currentUser.UserId, orderId, cancellationToken)).ToHttpResult();

    [HttpPut("orders/{orderId:guid}/table")]
    public async Task<IResult> UpdateTable(
        Guid orderId,
        [FromBody] UpdateOrderTableRequest request,
        CancellationToken cancellationToken) =>
        (await orderService.UpdateTableAsync(currentUser.UserId, orderId, request, cancellationToken)).ToHttpResult();

    [HttpPost("orders/{orderId:guid}/lines")]
    public async Task<IResult> AddLine(
        Guid orderId,
        [FromBody] AddOrderLineRequest request,
        [FromServices] IValidator<AddOrderLineRequest> validator,
        CancellationToken cancellationToken)
    {
        var validationResult = await validator.ValidateRequestAsync(request, cancellationToken);

        if (validationResult is not null)
        {
            return validationResult;
        }

        return (await orderService.AddLineAsync(currentUser.UserId, orderId, request, cancellationToken)).ToHttpResult();
    }

    [HttpPut("orders/lines/{lineId:guid}")]
    public async Task<IResult> UpdateLine(
        Guid lineId,
        [FromBody] UpdateOrderLineRequest request,
        CancellationToken cancellationToken) =>
        (await orderService.UpdateLineAsync(currentUser.UserId, lineId, request, cancellationToken)).ToHttpResult();

    [HttpDelete("orders/lines/{lineId:guid}")]
    public async Task<IResult> RemoveLine(Guid lineId, CancellationToken cancellationToken) =>
        (await orderService.RemoveLineAsync(currentUser.UserId, lineId, cancellationToken)).ToHttpResult();

    [HttpPost("orders/{orderId:guid}/pay/cash")]
    public async Task<IResult> PayCash(
        Guid orderId,
        [FromBody] PayCashRequest request,
        [FromServices] IValidator<PayCashRequest> validator,
        CancellationToken cancellationToken)
    {
        var validationResult = await validator.ValidateRequestAsync(request, cancellationToken);

        if (validationResult is not null)
        {
            return validationResult;
        }

        return (await orderService.PayCashAsync(currentUser.UserId, currentUser.Permissions, orderId, request, cancellationToken)).ToHttpResult();
    }

    [HttpPost("sync/orders/batch")]
    public async Task<IResult> SyncOfflineBatch(
        [FromBody] OrderSyncBatchRequest request,
        CancellationToken cancellationToken) =>
        (await orderService.SyncOfflineBatchAsync(currentUser.UserId, currentUser.Permissions, request, cancellationToken)).ToHttpResult();
}
