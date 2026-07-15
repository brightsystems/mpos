using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MposApi.Api.Extensions;
using MposApi.Application.Abstractions;
using MposApi.Application.Services;
using MposApi.Contracts.Invoices;

namespace MposApi.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/v1")]
public sealed class InvoicesController(
    IFiscalInvoiceService fiscalInvoiceService,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpGet("orders/{orderId:guid}/invoice")]
    public async Task<IResult> GetByOrder(Guid orderId, CancellationToken cancellationToken) =>
        (await fiscalInvoiceService.GetByOrderIdAsync(currentUser.UserId, orderId, cancellationToken)).ToHttpResult();

    [HttpPost("orders/{orderId:guid}/invoice/resend")]
    public async Task<IResult> ResendNotification(
        Guid orderId,
        [FromBody] ResendInvoiceNotificationRequest request,
        CancellationToken cancellationToken) =>
        (await fiscalInvoiceService.ResendNotificationAsync(currentUser.UserId, orderId, request, cancellationToken)).ToHttpResult();
}
