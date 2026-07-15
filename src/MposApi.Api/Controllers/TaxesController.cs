using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MposApi.Api.Extensions;
using MposApi.Application.Abstractions;
using MposApi.Application.Services;
using MposApi.Contracts.Taxes;

namespace MposApi.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/organizations/{organizationId:guid}/taxes")]
public sealed class TaxesController(
    ITaxService taxService,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<IResult> List(Guid organizationId, CancellationToken cancellationToken) =>
        (await taxService.ListAsync(currentUser.UserId, organizationId, cancellationToken)).ToHttpResult();

    [HttpPost]
    public async Task<IResult> Create(
        Guid organizationId,
        [FromBody] CreateTaxDefinitionRequest request,
        CancellationToken cancellationToken) =>
        (await taxService.CreateAsync(
            currentUser.UserId,
            currentUser.Roles,
            organizationId,
            request,
            cancellationToken)).ToHttpResult();

    [HttpPut("{taxId:guid}")]
    public async Task<IResult> Update(
        Guid organizationId,
        Guid taxId,
        [FromBody] UpdateTaxDefinitionRequest request,
        CancellationToken cancellationToken) =>
        (await taxService.UpdateAsync(
            currentUser.UserId,
            currentUser.Roles,
            organizationId,
            taxId,
            request,
            cancellationToken)).ToHttpResult();

    [HttpDelete("{taxId:guid}")]
    public async Task<IResult> Deactivate(
        Guid organizationId,
        Guid taxId,
        CancellationToken cancellationToken) =>
        (await taxService.DeactivateAsync(
            currentUser.UserId,
            currentUser.Roles,
            organizationId,
            taxId,
            cancellationToken)).ToHttpResult();
}
