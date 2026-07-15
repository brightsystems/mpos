using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MposApi.Api.Extensions;
using MposApi.Application.Abstractions;
using MposApi.Contracts.Inventory;

namespace MposApi.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/branches/{branchId:guid}/inventory")]
public sealed class InventoryController(
    IInventoryService inventoryService,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<IResult> GetByBranch(Guid branchId, CancellationToken cancellationToken) =>
        (await inventoryService.GetByBranchAsync(currentUser.UserId, branchId, cancellationToken)).ToHttpResult();

    [HttpGet("sync")]
    public async Task<IResult> Sync(Guid branchId, [FromQuery] DateTime? since, CancellationToken cancellationToken) =>
        (await inventoryService.SyncAsync(currentUser.UserId, branchId, since, cancellationToken)).ToHttpResult();

    [HttpPost("{inventoryItemId:guid}/adjust")]
    public async Task<IResult> Adjust(
        Guid branchId,
        Guid inventoryItemId,
        [FromBody] AdjustInventoryRequest request,
        [FromServices] IValidator<AdjustInventoryRequest> validator,
        CancellationToken cancellationToken)
    {
        var validationResult = await validator.ValidateRequestAsync(request, cancellationToken);

        if (validationResult is not null)
        {
            return validationResult;
        }

        return (await inventoryService.AdjustAsync(currentUser.UserId, currentUser.Roles, inventoryItemId, request, cancellationToken)).ToHttpResult();
    }
}
