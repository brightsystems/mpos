using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MposApi.Api.Extensions;
using MposApi.Application.Abstractions;
using MposApi.Application.Services;

namespace MposApi.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/organizations/{organizationId:guid}/settlements")]
public sealed class SettlementsController(
    ISettlementService settlementService,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<IResult> List(Guid organizationId, CancellationToken cancellationToken) =>
        (await settlementService.GetByOrganizationAsync(currentUser.UserId, organizationId, cancellationToken)).ToHttpResult();
}
