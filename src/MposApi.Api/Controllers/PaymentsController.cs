using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MposApi.Api.Extensions;
using MposApi.Application.Abstractions;
using MposApi.Application.Services;
using MposApi.Contracts.Payments;

namespace MposApi.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/v1")]
public sealed class PaymentsController(
    IPaymentService paymentService,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpPost("orders/{orderId:guid}/pay/chapa")]
    public async Task<IResult> InitiateChapa(
        Guid orderId,
        [FromBody] InitiateChapaPaymentRequest request,
        CancellationToken cancellationToken) =>
        (await paymentService.InitiateChapaAsync(
            currentUser.UserId,
            currentUser.Permissions,
            orderId,
            request,
            cancellationToken)).ToHttpResult();

    [HttpPost("orders/{orderId:guid}/pay/telebirr")]
    public async Task<IResult> InitiateTelebirr(
        Guid orderId,
        [FromBody] InitiateTelebirrPaymentRequest request,
        CancellationToken cancellationToken) =>
        (await paymentService.InitiateTelebirrAsync(
            currentUser.UserId,
            currentUser.Permissions,
            orderId,
            request,
            cancellationToken)).ToHttpResult();

    [HttpGet("payments/{paymentId:guid}")]
    public async Task<IResult> GetStatus(Guid paymentId, CancellationToken cancellationToken) =>
        (await paymentService.GetPaymentStatusAsync(currentUser.UserId, paymentId, cancellationToken)).ToHttpResult();
}
