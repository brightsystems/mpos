using MposApi.Application.Abstractions.Integrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace MposApi.Infrastructure.Integrations;

/// <summary>
/// Chapa payment mock for local development. Returns a fake checkout URL and always verifies successfully.
/// </summary>
public sealed class MockChapaClient(
    IConfiguration configuration,
    ILogger<MockChapaClient> logger) : IChapaClient
{
    public Task<ChapaInitializeResult> InitializePaymentAsync(
        ChapaInitializeRequest request,
        CancellationToken cancellationToken = default)
    {
        var publicBaseUrl = configuration["App:PublicBaseUrl"] ?? "http://localhost:5150";
        var checkoutUrl = $"{publicBaseUrl.TrimEnd('/')}/api/v1/dev/chapa/mock-checkout?tx_ref={Uri.EscapeDataString(request.TxRef)}";

        logger.LogInformation(
            "Mock Chapa initialize txRef={TxRef} amount={Amount} checkout={CheckoutUrl}",
            request.TxRef,
            request.Amount,
            checkoutUrl);

        return Task.FromResult(new ChapaInitializeResult(true, checkoutUrl, null));
    }

    public Task<ChapaVerifyResult> VerifyPaymentAsync(string txRef, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Mock Chapa verify success for txRef={TxRef}", txRef);

        return Task.FromResult(new ChapaVerifyResult(true, "success", $"MOCK-REF-{txRef}"));
    }
}
