using MposApi.Application.Abstractions.Integrations;
using MposApi.Infrastructure.Integrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace MposApi.Tests;

public class MockTelebirrClientTests
{
    [Fact]
    public async Task InitializePaymentAsync_ReturnsLocalMockCheckoutUrl()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["App:PublicBaseUrl"] = "http://localhost:5150",
            })
            .Build();

        var client = new MockTelebirrClient(config, NullLogger<MockTelebirrClient>.Instance);
        var credentials = new TelebirrCredentials(
            "fabric-app",
            "fabric-secret",
            "merchant-app",
            "merchant-code",
            "-----BEGIN PRIVATE KEY-----\nAB\n-----END PRIVATE KEY-----",
            "https://example/base",
            "https://example/web");

        var result = await client.InitializePaymentAsync(
            new TelebirrInitializeRequest(
                credentials,
                125.50m,
                "TB-OUT-TRADE-001",
                "ORDER-1",
                "http://localhost:5150/api/v1/webhooks/telebirr",
                "http://localhost:5150/return"),
            CancellationToken.None);

        Assert.True(result.Success);
        Assert.Equal("MOCK-PREPAY-TB-OUT-TRADE-001", result.PrepayId);
        Assert.Contains("/api/v1/dev/mock-telebirr-checkout", result.CheckoutUrl, StringComparison.Ordinal);
        Assert.Contains("out_trade_no=TB-OUT-TRADE-001", result.CheckoutUrl, StringComparison.Ordinal);
    }

    [Fact]
    public async Task VerifyPaymentAsync_ReturnsCompleted()
    {
        var config = new ConfigurationBuilder().Build();
        var client = new MockTelebirrClient(config, NullLogger<MockTelebirrClient>.Instance);
        var credentials = new TelebirrCredentials("a", "b", "c", "d", "key", "https://base", "https://web");

        var result = await client.VerifyPaymentAsync(credentials, "TB-123", CancellationToken.None);

        Assert.True(result.Success);
        Assert.Equal("Completed", result.Status);
        Assert.Equal("MOCK-TRANS-TB-123", result.TransId);
    }
}
