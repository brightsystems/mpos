using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MposApi.Api.Extensions;
using MposApi.Application.Abstractions;
using MposApi.Application.Services;
using MposApi.Contracts.Payments;

namespace MposApi.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/organizations/{organizationId:guid}/payment-settings")]
public sealed class PaymentSettingsController(
    IPaymentSettingsService paymentSettingsService,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<IResult> Get(Guid organizationId, CancellationToken cancellationToken) =>
        (await paymentSettingsService.GetAsync(currentUser.UserId, organizationId, cancellationToken)).ToHttpResult();

    [HttpPut]
    public async Task<IResult> Upsert(
        Guid organizationId,
        [FromBody] UpsertOrganizationPaymentSettingsRequest request,
        CancellationToken cancellationToken) =>
        (await paymentSettingsService.UpsertAsync(
            currentUser.UserId,
            currentUser.Roles,
            organizationId,
            request,
            cancellationToken)).ToHttpResult();
}

[Authorize]
[ApiController]
[Route("api/v1/branches/{branchId:guid}/payment-methods")]
public sealed class BranchPaymentMethodsController(
    IPaymentSettingsService paymentSettingsService,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<IResult> Get(Guid branchId, CancellationToken cancellationToken) =>
        (await paymentSettingsService.GetBranchPaymentMethodsAsync(
            currentUser.UserId,
            branchId,
            cancellationToken)).ToHttpResult();
}
