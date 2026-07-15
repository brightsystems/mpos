using System.Net.Http.Json;
using System.Text.Json;
using MposApi.Application.Abstractions.Integrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace MposApi.Infrastructure.Integrations;

public sealed class ChapaClient(
    HttpClient httpClient,
    IConfiguration configuration,
    ILogger<ChapaClient> logger) : IChapaClient
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public async Task<ChapaInitializeResult> InitializePaymentAsync(
        ChapaInitializeRequest request,
        CancellationToken cancellationToken = default)
    {
        var secretKey = configuration["Chapa:SecretKey"];

        if (string.IsNullOrWhiteSpace(secretKey))
        {
            return new ChapaInitializeResult(false, null, "Chapa secret key is not configured.");
        }

        var payload = new
        {
            amount = request.Amount.ToString("F2"),
            currency = request.Currency,
            email = request.Email,
            first_name = request.FirstName,
            last_name = request.LastName,
            phone_number = request.PhoneNumber,
            tx_ref = request.TxRef,
            callback_url = request.CallbackUrl,
            return_url = request.ReturnUrl,
        };

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "https://api.chapa.co/v1/transaction/initialize");
        httpRequest.Headers.Add("Authorization", $"Bearer {secretKey}");
        httpRequest.Content = JsonContent.Create(payload);

        try
        {
            var response = await httpClient.SendAsync(httpRequest, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            var parsed = JsonSerializer.Deserialize<ChapaInitResponse>(body, JsonOptions);

            if (parsed?.Status == "success" && !string.IsNullOrWhiteSpace(parsed.Data?.CheckoutUrl))
            {
                return new ChapaInitializeResult(true, parsed.Data.CheckoutUrl, null);
            }

            logger.LogWarning("Chapa initialize failed: {Body}", body);

            return new ChapaInitializeResult(false, null, parsed?.Message ?? "Chapa initialization failed.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Chapa initialize error");

            return new ChapaInitializeResult(false, null, ex.Message);
        }
    }

    public async Task<ChapaVerifyResult> VerifyPaymentAsync(string txRef, CancellationToken cancellationToken = default)
    {
        var secretKey = configuration["Chapa:SecretKey"];

        if (string.IsNullOrWhiteSpace(secretKey))
        {
            return new ChapaVerifyResult(false, null, null);
        }

        using var httpRequest = new HttpRequestMessage(HttpMethod.Get, $"https://api.chapa.co/v1/transaction/verify/{txRef}");
        httpRequest.Headers.Add("Authorization", $"Bearer {secretKey}");

        try
        {
            var response = await httpClient.SendAsync(httpRequest, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            var parsed = JsonSerializer.Deserialize<ChapaVerifyResponse>(body, JsonOptions);

            var status = parsed?.Data?.Status;
            var success = string.Equals(status, "success", StringComparison.OrdinalIgnoreCase);

            return new ChapaVerifyResult(success, status, parsed?.Data?.Reference);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Chapa verify error for {TxRef}", txRef);

            return new ChapaVerifyResult(false, null, null);
        }
    }

    private sealed class ChapaInitResponse
    {
        public string? Status { get; set; }

        public string? Message { get; set; }

        public ChapaInitData? Data { get; set; }
    }

    private sealed class ChapaInitData
    {
        public string? CheckoutUrl { get; set; }
    }

    private sealed class ChapaVerifyResponse
    {
        public ChapaVerifyData? Data { get; set; }
    }

    private sealed class ChapaVerifyData
    {
        public string? Status { get; set; }

        public string? Reference { get; set; }
    }
}
