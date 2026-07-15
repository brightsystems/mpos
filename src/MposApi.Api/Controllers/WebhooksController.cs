using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MposApi.Api.Extensions;
using MposApi.Application.Services;
using MposApi.Contracts.Payments;

namespace MposApi.Api.Controllers;

[AllowAnonymous]
[ApiController]
[Route("api/v1/webhooks")]
public sealed class WebhooksController(IPaymentService paymentService) : ControllerBase
{
    [HttpPost("chapa")]
    [HttpGet("chapa")]
    public async Task<IResult> Chapa(CancellationToken cancellationToken)
    {
        ChapaWebhookPayload payload;
        string? rawBody = null;

        if (Request.Method == HttpMethods.Get || Request.Query.Count > 0)
        {
            payload = new ChapaWebhookPayload(
                Request.Query["event"],
                Request.Query["trx_ref"],
                Request.Query["status"],
                Request.Query["ref_id"]);
        }
        else
        {
            using var reader = new StreamReader(Request.Body);
            rawBody = await reader.ReadToEndAsync(cancellationToken);

            if (string.IsNullOrWhiteSpace(rawBody))
            {
                return Results.BadRequest();
            }

            payload = JsonSerializer.Deserialize<ChapaWebhookPayload>(rawBody, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
            }) ?? new ChapaWebhookPayload(null, null, null, null);
        }

        return (await paymentService.HandleChapaWebhookAsync(payload, rawBody, cancellationToken)).ToHttpResult();
    }

    [HttpPost("telebirr")]
    public async Task<IResult> Telebirr(CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(Request.Body);
        var rawBody = await reader.ReadToEndAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(rawBody))
        {
            return Results.BadRequest();
        }

        TelebirrWebhookPayload payload;
        try
        {
            payload = JsonSerializer.Deserialize<TelebirrWebhookPayload>(rawBody, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
            }) ?? new TelebirrWebhookPayload(null, null, null, null, null, null);

            // Also accept snake_case notify fields common to Telebirr
            using var doc = JsonDocument.Parse(rawBody);
            var root = doc.RootElement;
            payload = payload with
            {
                OutTradeNo = payload.OutTradeNo
                    ?? GetString(root, "outTradeNo")
                    ?? GetString(root, "out_trade_no")
                    ?? GetString(root, "merch_order_id"),
                MerchOrderId = payload.MerchOrderId ?? GetString(root, "merch_order_id"),
                TransId = payload.TransId ?? GetString(root, "trans_id") ?? GetString(root, "transId"),
                TradeStatus = payload.TradeStatus ?? GetString(root, "trade_status") ?? GetString(root, "tradeStatus"),
                TotalAmount = payload.TotalAmount ?? GetString(root, "total_amount") ?? GetString(root, "totalAmount"),
                Sign = payload.Sign ?? GetString(root, "sign"),
            };
        }
        catch
        {
            return Results.BadRequest();
        }

        return (await paymentService.HandleTelebirrWebhookAsync(payload, rawBody, cancellationToken)).ToHttpResult();
    }

    private static string? GetString(JsonElement element, string name) =>
        element.TryGetProperty(name, out var prop) && prop.ValueKind == JsonValueKind.String
            ? prop.GetString()
            : null;
}
