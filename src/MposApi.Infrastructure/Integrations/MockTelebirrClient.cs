using MposApi.Application.Abstractions.Integrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace MposApi.Infrastructure.Integrations;

/// <summary>
/// In-process Telebirr mock for local development. Returns a local checkout URL that completes via notify.
/// </summary>
public sealed class MockTelebirrClient(
    IConfiguration configuration,
    ILogger<MockTelebirrClient> logger) : ITelebirrClient
{
    public Task<TelebirrInitializeResult> InitializePaymentAsync(
        TelebirrInitializeRequest request,
        CancellationToken cancellationToken = default)
    {
        var publicBase = configuration["App:PublicBaseUrl"] ?? "http://localhost:5150";
        var prepayId = $"MOCK-PREPAY-{request.OutTradeNo}";
        var checkoutUrl = $"{publicBase}/api/v1/dev/mock-telebirr-checkout?out_trade_no={Uri.EscapeDataString(request.OutTradeNo)}";

        logger.LogInformation(
            "Mock Telebirr initialize outTradeNo={OutTradeNo} amount={Amount} checkout={CheckoutUrl}",
            request.OutTradeNo,
            request.Amount,
            checkoutUrl);

        return Task.FromResult(new TelebirrInitializeResult(true, prepayId, checkoutUrl, null));
    }

    public Task<TelebirrVerifyResult> VerifyPaymentAsync(
        TelebirrCredentials credentials,
        string outTradeNo,
        CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Mock Telebirr verify success for outTradeNo={OutTradeNo}", outTradeNo);
        return Task.FromResult(new TelebirrVerifyResult(true, "Completed", $"MOCK-TRANS-{outTradeNo}"));
    }
}
