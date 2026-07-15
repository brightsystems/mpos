using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MposApi.Api.Extensions;
using MposApi.Application.Abstractions;
using MposApi.Contracts.Menu;

namespace MposApi.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/v1")]
public sealed class MenuController(
    IMenuService menuService,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpPost("organizations/{organizationId:guid}/menu/categories")]
    public async Task<IResult> CreateOrgCategory(
        Guid organizationId,
        [FromBody] CreateMenuCategoryRequest request,
        CancellationToken cancellationToken) =>
        (await menuService.CreateOrgCategoryAsync(currentUser.UserId, currentUser.Roles, organizationId, request, cancellationToken)).ToHttpResult();

    [HttpPost("branches/{branchId:guid}/menu/categories")]
    public async Task<IResult> CreateBranchCategory(
        Guid branchId,
        [FromBody] CreateMenuCategoryRequest request,
        CancellationToken cancellationToken) =>
        (await menuService.CreateBranchCategoryAsync(currentUser.UserId, currentUser.Roles, branchId, request, cancellationToken)).ToHttpResult();

    [HttpGet("organizations/{organizationId:guid}/menu/categories")]
    public async Task<IResult> GetOrgCategories(
        Guid organizationId,
        CancellationToken cancellationToken) =>
        (await menuService.GetCategoriesAsync(currentUser.UserId, organizationId, null, cancellationToken)).ToHttpResult();

    [HttpGet("branches/{branchId:guid}/menu/categories")]
    public async Task<IResult> GetBranchCategories(
        Guid branchId,
        CancellationToken cancellationToken) =>
        (await menuService.GetBranchCategoriesAsync(currentUser.UserId, branchId, cancellationToken)).ToHttpResult();

    [HttpPost("organizations/{organizationId:guid}/menu/items")]
    public async Task<IResult> CreateOrgItem(
        Guid organizationId,
        [FromBody] CreateMenuItemRequest request,
        [FromServices] IValidator<CreateMenuItemRequest> validator,
        CancellationToken cancellationToken)
    {
        var validationResult = await validator.ValidateRequestAsync(request, cancellationToken);

        if (validationResult is not null)
        {
            return validationResult;
        }

        return (await menuService.CreateOrgItemAsync(currentUser.UserId, currentUser.Roles, organizationId, request, cancellationToken)).ToHttpResult();
    }

    [HttpPost("branches/{branchId:guid}/menu/items")]
    public async Task<IResult> CreateBranchItem(
        Guid branchId,
        [FromBody] CreateMenuItemRequest request,
        [FromServices] IValidator<CreateMenuItemRequest> validator,
        CancellationToken cancellationToken)
    {
        var validationResult = await validator.ValidateRequestAsync(request, cancellationToken);

        if (validationResult is not null)
        {
            return validationResult;
        }

        return (await menuService.CreateBranchItemAsync(currentUser.UserId, currentUser.Roles, branchId, request, cancellationToken)).ToHttpResult();
    }

    [HttpPut("menu/items/{itemId:guid}")]
    public async Task<IResult> UpdateItem(
        Guid itemId,
        [FromBody] UpdateMenuItemRequest request,
        CancellationToken cancellationToken) =>
        (await menuService.UpdateItemAsync(currentUser.UserId, currentUser.Roles, itemId, request, cancellationToken)).ToHttpResult();

    [HttpPut("branches/{branchId:guid}/menu/items/{menuItemId:guid}/override")]
    public async Task<IResult> UpsertOverride(
        Guid branchId,
        Guid menuItemId,
        [FromBody] UpsertBranchMenuOverrideRequest request,
        CancellationToken cancellationToken) =>
        (await menuService.UpsertBranchOverrideAsync(currentUser.UserId, currentUser.Roles, branchId, menuItemId, request, cancellationToken)).ToHttpResult();

    [HttpGet("branches/{branchId:guid}/menu")]
    public async Task<IResult> GetBranchMenu(
        Guid branchId,
        [FromQuery] DateTime? since,
        CancellationToken cancellationToken) =>
        (await menuService.GetBranchMenuAsync(currentUser.UserId, branchId, since, cancellationToken)).ToHttpResult();
}
