using MposApi.Application.Services;
using MposApi.Contracts.Payments;
using MposApi.Infrastructure.Persistence.Seeding;
using Microsoft.AspNetCore.Mvc;

namespace MposApi.Api.Controllers;

[ApiController]
[Route("api/v1/dev")]
public sealed class DevController(
    IWebHostEnvironment environment,
    IPaymentService paymentService) : ControllerBase
{
    [HttpGet("seed-info")]
    public IActionResult GetSeedInfo()
    {
        if (!environment.IsDevelopment())
        {
            return NotFound();
        }

        return Ok(new
        {
            organizationId = SeedIds.OrganizationId,
            branchId = SeedIds.BranchId,
            organizationName = SeedIds.DemoOrgName,
            users = new[]
            {
                new { role = "Owner", phone = SeedIds.OwnerPhone, userId = SeedIds.OwnerUserId },
                new { role = "BranchManager", phone = SeedIds.ManagerPhone, userId = SeedIds.ManagerUserId },
                new { role = "Waiter", phone = SeedIds.WaiterPhone, userId = SeedIds.WaiterUserId },
                new { role = "Cashier", phone = SeedIds.CashierPhone, userId = SeedIds.CashierUserId },
                new { role = "PlatformAdmin", phone = SeedIds.PlatformAdminPhone, userId = SeedIds.PlatformAdminUserId },
            },
            menuItems = new[]
            {
                new { id = SeedIds.MenuInjeraId, name = "Injera Combo", price = 120 },
                new { id = SeedIds.MenuTibsId, name = "Tibs", price = 180 },
                new { id = SeedIds.MenuCoffeeId, name = "Ethiopian Coffee", price = 45 },
                new { id = SeedIds.MenuWaterId, name = "Bottled Water", price = 25 },
            },
            notes = new[]
            {
                "OTP: POST /api/v1/auth/otp/request then use devOtp from the response.",
                "Shift login: manager generates QR for waiter, then POST /api/v1/auth/shift/login.",
                "MOR, Chapa, and Telebirr are mocked when Mor:UseMock / Chapa:UseMock / Telebirr:UseMock are true.",
                "Clients must send X-App-Id and X-App-Secret (see ClientApps in appsettings).",
            },
        });
    }

    [HttpGet("chapa/mock-checkout")]
    public async Task<IActionResult> MockChapaCheckout([FromQuery(Name = "tx_ref")] string txRef, CancellationToken cancellationToken)
    {
        if (!environment.IsDevelopment())
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(txRef))
        {
            return BadRequest("tx_ref is required.");
        }

        await paymentService.HandleChapaWebhookAsync(
            new ChapaWebhookPayload("charge.success", txRef, "success", $"MOCK-REF-{txRef}"),
            null,
            cancellationToken);

        return Content(
            $"""
            <!DOCTYPE html>
            <html>
            <head><title>Mock Chapa Checkout</title></head>
            <body style="font-family: sans-serif; padding: 2rem;">
              <h1>Mock Chapa payment completed</h1>
              <p>Transaction reference: {txRef}</p>
              <p>You can close this tab and return to the POS app.</p>
            </body>
            </html>
            """,
            "text/html");
    }

    [HttpPost("chapa/complete")]
    public async Task<IActionResult> CompleteChapaPayment([FromBody] CompleteChapaRequest request, CancellationToken cancellationToken)
    {
        if (!environment.IsDevelopment())
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(request.TxRef))
        {
            return BadRequest("txRef is required.");
        }

        var result = await paymentService.HandleChapaWebhookAsync(
            new ChapaWebhookPayload("charge.success", request.TxRef, "success", $"MOCK-REF-{request.TxRef}"),
            null,
            cancellationToken);

        if (!result.IsSuccess)
        {
            return BadRequest(new { success = false, message = result.Error });
        }

        return Ok(new { success = true, message = "Chapa payment completed (mock)." });
    }

    [HttpGet("mock-telebirr-checkout")]
    public async Task<IActionResult> MockTelebirrCheckout(
        [FromQuery(Name = "out_trade_no")] string outTradeNo,
        CancellationToken cancellationToken)
    {
        if (!environment.IsDevelopment())
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(outTradeNo))
        {
            return BadRequest("out_trade_no is required.");
        }

        await paymentService.HandleTelebirrWebhookAsync(
            new TelebirrWebhookPayload(outTradeNo, outTradeNo, $"MOCK-TRANS-{outTradeNo}", "Completed", null, null),
            null,
            cancellationToken);

        return Content(
            $"""
            <!DOCTYPE html>
            <html>
            <head><title>Mock Telebirr Checkout</title></head>
            <body style="font-family: sans-serif; padding: 2rem;">
              <h1>Mock Telebirr payment completed</h1>
              <p>Out trade no: {outTradeNo}</p>
              <p>You can close this tab and return to the POS app.</p>
            </body>
            </html>
            """,
            "text/html");
    }

    public sealed record CompleteChapaRequest(string TxRef);
}
