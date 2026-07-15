using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MposApi.Api.Extensions;
using MposApi.Application.Abstractions;
using MposApi.Application.Services;
using MposApi.Contracts.Invoices;

namespace MposApi.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/organizations/{organizationId:guid}/mor-settings")]
public sealed class MorSettingsController(
    IMorSettingsService morSettingsService,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<IResult> Get(Guid organizationId, CancellationToken cancellationToken) =>
        (await morSettingsService.GetAsync(currentUser.UserId, organizationId, cancellationToken)).ToHttpResult();

    [HttpPut]
    public async Task<IResult> Upsert(
        Guid organizationId,
        [FromBody] UpsertOrganizationMorSettingsRequest request,
        CancellationToken cancellationToken) =>
        (await morSettingsService.UpsertAsync(
            currentUser.UserId,
            currentUser.Roles,
            organizationId,
            request,
            cancellationToken)).ToHttpResult();
}
