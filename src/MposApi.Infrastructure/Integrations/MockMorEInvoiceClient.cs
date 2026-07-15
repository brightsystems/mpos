using System.Collections.Concurrent;
using System.Text.Json;
using MposApi.Application.Abstractions.Integrations;
using Microsoft.Extensions.Logging;

namespace MposApi.Infrastructure.Integrations;

/// <summary>
/// In-process MOR e-invoice mock for local development. Returns deterministic fiscal identifiers.
/// </summary>
public sealed class MockMorEInvoiceClient(ILogger<MockMorEInvoiceClient> logger) : IMorEInvoiceClient
{
    private static readonly ConcurrentDictionary<string, int> Counters = new();
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public Task<MorAuthResult> LoginAsync(MorAuthRequest request, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Mock MOR login for TIN {Tin}", request.Tin);

        return Task.FromResult(new MorAuthResult(true, "mock-mor-access-token", "mock-mor-refresh-token", 3600, null));
    }

    public Task<MorRegisterResult> RegisterInvoiceAsync(
        string accessToken,
        object payload,
        string baseUrl,
        CancellationToken cancellationToken = default)
    {
        var documentNumber = ExtractDocumentNumber(payload);
        var sequence = Counters.AddOrUpdate("invoice", 1, static (_, current) => current + 1);
        var irn = $"MOCK-IRN-{DateTime.UtcNow:yyyyMMdd}-{sequence:D6}";
        var signedQr = $"MOCK-QR-{irn}";
        var signedInvoice = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes($"{{\"irn\":\"{irn}\"}}"));

        logger.LogInformation(
            "Mock MOR register invoice doc={DocumentNumber} irn={Irn} baseUrl={BaseUrl}",
            documentNumber,
            irn,
            baseUrl);

        return Task.FromResult(new MorRegisterResult(
            true,
            irn,
            signedQr,
            signedInvoice,
            documentNumber ?? sequence.ToString(),
            "SUBMITTED",
            null));
    }

    public Task<MorSalesReceiptResult> RegisterSalesReceiptAsync(
        string accessToken,
        object payload,
        string baseUrl,
        CancellationToken cancellationToken = default)
    {
        var sequence = Counters.AddOrUpdate("receipt", 1, static (_, current) => current + 1);
        var rrn = $"MOCK-RRN-{DateTime.UtcNow:yyyyMMdd}-{sequence:D6}";
        var qr = $"MOCK-RECEIPT-QR-{rrn}";

        logger.LogInformation("Mock MOR sales receipt rrn={Rrn}", rrn);

        return Task.FromResult(new MorSalesReceiptResult(true, rrn, qr, null));
    }

    public Task<MorVerifyResult> VerifyInvoiceAsync(
        string accessToken,
        string irn,
        string baseUrl,
        CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Mock MOR verify irn={Irn}", irn);

        return Task.FromResult(new MorVerifyResult(true, irn, null));
    }

    private static string? ExtractDocumentNumber(object payload)
    {
        try
        {
            var json = JsonSerializer.Serialize(payload, JsonOptions);
            using var document = JsonDocument.Parse(json);

            if (document.RootElement.TryGetProperty("DocumentDetails", out var details) &&
                details.TryGetProperty("DocumentNumber", out var docNumber))
            {
                return docNumber.GetString();
            }
        }
        catch
        {
            // Ignore parse errors — mock still succeeds.
        }

        return null;
    }
}
