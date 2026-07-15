using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using MposApi.Application.Abstractions.Integrations;
using Microsoft.Extensions.Logging;

namespace MposApi.Infrastructure.Integrations;

public sealed class MorEInvoiceClient(HttpClient httpClient, ILogger<MorEInvoiceClient> logger) : IMorEInvoiceClient
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public async Task<MorAuthResult> LoginAsync(MorAuthRequest request, CancellationToken cancellationToken = default)
    {
        var url = $"{request.BaseUrl.TrimEnd('/')}/auth/login";
        var payload = new
        {
            clientId = request.ClientId,
            clientSecret = request.ClientSecret,
            apikey = request.ApiKey,
            tin = request.Tin,
        };

        try
        {
            var response = await httpClient.PostAsJsonAsync(url, payload, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            var parsed = JsonSerializer.Deserialize<MorLoginResponse>(body, JsonOptions);

            if (parsed?.Data?.AccessToken is not null)
            {
                return new MorAuthResult(true, parsed.Data.AccessToken, parsed.Data.RefreshToken, parsed.Data.ExpiresIn, null);
            }

            logger.LogWarning("MOR login failed: {Body}", body);

            return new MorAuthResult(false, null, null, null, parsed?.Message ?? "MOR login failed.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "MOR login error");

            return new MorAuthResult(false, null, null, null, ex.Message);
        }
    }

    public async Task<MorRegisterResult> RegisterInvoiceAsync(
        string accessToken,
        object payload,
        string baseUrl,
        CancellationToken cancellationToken = default)
    {
        var url = $"{baseUrl.TrimEnd('/')}/v1/register";

        return await PostMorAsync<MorRegisterResponse, MorRegisterResult>(url, accessToken, payload, cancellationToken, response =>
            response.Body?.Irn is not null
                ? new MorRegisterResult(
                    true,
                    response.Body.Irn,
                    response.Body.SignedQr,
                    response.Body.SignedInvoice,
                    response.Body.DocumentNumber,
                    response.Body.Status,
                    null)
                : new MorRegisterResult(false, null, null, null, null, null, response.Message ?? "MOR registration failed."));
    }

    public async Task<MorSalesReceiptResult> RegisterSalesReceiptAsync(
        string accessToken,
        object payload,
        string baseUrl,
        CancellationToken cancellationToken = default)
    {
        var url = $"{baseUrl.TrimEnd('/')}/v1/receipt/sales";

        return await PostMorAsync<MorReceiptResponse, MorSalesReceiptResult>(url, accessToken, payload, cancellationToken, response =>
            response.Body?.Rrn is not null
                ? new MorSalesReceiptResult(true, response.Body.Rrn, response.Body.Qr, null)
                : new MorSalesReceiptResult(false, null, null, response.Message ?? "MOR sales receipt failed."));
    }

    public async Task<MorVerifyResult> VerifyInvoiceAsync(
        string accessToken,
        string irn,
        string baseUrl,
        CancellationToken cancellationToken = default)
    {
        var url = $"{baseUrl.TrimEnd('/')}/v1/verify";

        return await PostMorAsync<MorVerifyResponse, MorVerifyResult>(url, accessToken, new { irn }, cancellationToken, response =>
            response.Body?.Irn is not null
                ? new MorVerifyResult(true, response.Body.Irn, null)
                : new MorVerifyResult(false, null, response.Message ?? "MOR verification failed."));
    }

    private async Task<TMapped> PostMorAsync<TResponse, TMapped>(
        string url,
        string accessToken,
        object payload,
        CancellationToken cancellationToken,
        Func<TResponse, TMapped> mapSuccess)
        where TResponse : MorBaseResponse
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        request.Content = JsonContent.Create(payload);

        try
        {
            var response = await httpClient.SendAsync(request, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            var parsed = JsonSerializer.Deserialize<TResponse>(body, JsonOptions);

            if (response.IsSuccessStatusCode && parsed is not null)
            {
                return mapSuccess(parsed);
            }

            logger.LogWarning("MOR request failed {Url}: {Status} {Body}", url, response.StatusCode, body);

            if (typeof(TMapped) == typeof(MorRegisterResult))
            {
                return (TMapped)(object)new MorRegisterResult(false, null, null, null, null, null, parsed?.Message ?? body);
            }

            if (typeof(TMapped) == typeof(MorSalesReceiptResult))
            {
                return (TMapped)(object)new MorSalesReceiptResult(false, null, null, parsed?.Message ?? body);
            }

            return (TMapped)(object)new MorVerifyResult(false, null, parsed?.Message ?? body);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "MOR request error {Url}", url);

            if (typeof(TMapped) == typeof(MorRegisterResult))
            {
                return (TMapped)(object)new MorRegisterResult(false, null, null, null, null, null, ex.Message);
            }

            if (typeof(TMapped) == typeof(MorSalesReceiptResult))
            {
                return (TMapped)(object)new MorSalesReceiptResult(false, null, null, ex.Message);
            }

            return (TMapped)(object)new MorVerifyResult(false, null, ex.Message);
        }
    }

    private class MorBaseResponse
    {
        public int StatusCode { get; set; }

        public string? Message { get; set; }

        public string? Status { get; set; }
    }

    private sealed class MorLoginResponse
    {
        public MorLoginData? Data { get; set; }

        public string? Message { get; set; }

        public string? Status { get; set; }
    }

    private sealed class MorLoginData
    {
        public string? AccessToken { get; set; }

        public string? RefreshToken { get; set; }

        public int? ExpiresIn { get; set; }
    }

    private sealed class MorRegisterResponse : MorBaseResponse
    {
        public MorRegisterBody? Body { get; set; }
    }

    private sealed class MorRegisterBody
    {
        public string? Irn { get; set; }

        public string? SignedQr { get; set; }

        public string? SignedInvoice { get; set; }

        public string? DocumentNumber { get; set; }

        public string? Status { get; set; }
    }

    private sealed class MorReceiptResponse : MorBaseResponse
    {
        public MorReceiptBody? Body { get; set; }
    }

    private sealed class MorReceiptBody
    {
        public string? Rrn { get; set; }

        public string? Qr { get; set; }

        public string? Status { get; set; }
    }

    private sealed class MorVerifyResponse : MorBaseResponse
    {
        public MorVerifyBody? Body { get; set; }
    }

    private sealed class MorVerifyBody
    {
        public string? Irn { get; set; }
    }
}
