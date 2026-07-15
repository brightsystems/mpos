using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MposApi.Application.Abstractions.Integrations;
using Microsoft.Extensions.Logging;

namespace MposApi.Infrastructure.Integrations;

public sealed class TelebirrClient(HttpClient httpClient, ILogger<TelebirrClient> logger) : ITelebirrClient
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public async Task<TelebirrInitializeResult> InitializePaymentAsync(
        TelebirrInitializeRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var token = await ApplyFabricTokenAsync(request.Credentials, cancellationToken);
            if (string.IsNullOrWhiteSpace(token))
            {
                return new TelebirrInitializeResult(false, null, null, "Failed to obtain Telebirr fabric token.");
            }

            var nonce = Guid.NewGuid().ToString("N");
            var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
            var amount = request.Amount.ToString("0.00", CultureInfo.InvariantCulture);

            var bizContent = new Dictionary<string, object?>
            {
                ["notify_url"] = request.NotifyUrl,
                ["redirect_url"] = request.ReturnUrl,
                ["appid"] = request.Credentials.MerchantAppId,
                ["merch_code"] = request.Credentials.MerchantCode,
                ["merch_order_id"] = request.OutTradeNo,
                ["title"] = request.Title,
                ["total_amount"] = amount,
                ["trans_currency"] = "ETB",
                ["timeout_express"] = "120m",
                ["business_type"] = "BuyGoods",
                ["payee_identifier"] = request.Credentials.MerchantCode,
                ["payee_identifier_type"] = "04",
                ["payee_type"] = "5000",
            };

            var body = new Dictionary<string, object?>
            {
                ["timestamp"] = timestamp,
                ["nonce_str"] = nonce,
                ["method"] = "payment.preorder",
                ["version"] = "1.0",
                ["biz_content"] = bizContent,
            };

            body["sign"] = Sign(body, request.Credentials.PrivateKeyPem);
            body["sign_type"] = "SHA256WithRSA";

            using var message = new HttpRequestMessage(HttpMethod.Post, Combine(request.Credentials.BaseUrl, "/payment/v1/merchant/preOrder"));
            message.Headers.TryAddWithoutValidation("X-APP-Key", request.Credentials.FabricAppId);
            message.Headers.TryAddWithoutValidation("Authorization", token);
            message.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");

            using var response = await httpClient.SendAsync(message, cancellationToken);
            var raw = await response.Content.ReadAsStringAsync(cancellationToken);
            using var doc = JsonDocument.Parse(raw);
            var root = doc.RootElement;

            var prepayId = TryGetString(root, "prepay_id")
                ?? TryGetNested(root, "biz_content", "prepay_id")
                ?? TryGetNested(root, "data", "prepay_id");

            if (string.IsNullOrWhiteSpace(prepayId))
            {
                logger.LogWarning("Telebirr preOrder failed: {Body}", raw);
                return new TelebirrInitializeResult(false, null, null, "Telebirr preOrder failed.");
            }

            var checkoutUrl = BuildCheckoutUrl(request.Credentials, prepayId, nonce, timestamp);
            return new TelebirrInitializeResult(true, prepayId, checkoutUrl, null);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Telebirr initialize error");
            return new TelebirrInitializeResult(false, null, null, ex.Message);
        }
    }

    public async Task<TelebirrVerifyResult> VerifyPaymentAsync(
        TelebirrCredentials credentials,
        string outTradeNo,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var token = await ApplyFabricTokenAsync(credentials, cancellationToken);
            if (string.IsNullOrWhiteSpace(token))
            {
                return new TelebirrVerifyResult(false, null, null);
            }

            var nonce = Guid.NewGuid().ToString("N");
            var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
            var bizContent = new Dictionary<string, object?>
            {
                ["appid"] = credentials.MerchantAppId,
                ["merch_code"] = credentials.MerchantCode,
                ["merch_order_id"] = outTradeNo,
            };

            var body = new Dictionary<string, object?>
            {
                ["timestamp"] = timestamp,
                ["nonce_str"] = nonce,
                ["method"] = "payment.queryorder",
                ["version"] = "1.0",
                ["biz_content"] = bizContent,
            };
            body["sign"] = Sign(body, credentials.PrivateKeyPem);
            body["sign_type"] = "SHA256WithRSA";

            using var message = new HttpRequestMessage(HttpMethod.Post, Combine(credentials.BaseUrl, "/payment/v1/merchant/queryOrder"));
            message.Headers.TryAddWithoutValidation("X-APP-Key", credentials.FabricAppId);
            message.Headers.TryAddWithoutValidation("Authorization", token);
            message.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");

            using var response = await httpClient.SendAsync(message, cancellationToken);
            var raw = await response.Content.ReadAsStringAsync(cancellationToken);
            using var doc = JsonDocument.Parse(raw);
            var root = doc.RootElement;
            var status = TryGetString(root, "trade_status")
                ?? TryGetNested(root, "biz_content", "trade_status")
                ?? TryGetNested(root, "data", "trade_status");
            var transId = TryGetString(root, "trans_id")
                ?? TryGetNested(root, "biz_content", "trans_id")
                ?? TryGetNested(root, "data", "trans_id");

            var success = string.Equals(status, "Completed", StringComparison.OrdinalIgnoreCase)
                || string.Equals(status, "Success", StringComparison.OrdinalIgnoreCase)
                || string.Equals(status, "PAY_SUCCESS", StringComparison.OrdinalIgnoreCase);

            return new TelebirrVerifyResult(success, status, transId);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Telebirr verify error for {OutTradeNo}", outTradeNo);
            return new TelebirrVerifyResult(false, null, null);
        }
    }

    private async Task<string?> ApplyFabricTokenAsync(TelebirrCredentials credentials, CancellationToken cancellationToken)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, Combine(credentials.BaseUrl, "/payment/v1/token"));
        message.Headers.TryAddWithoutValidation("X-APP-Key", credentials.FabricAppId);
        message.Content = new StringContent(
            JsonSerializer.Serialize(new { appSecret = credentials.FabricAppSecret }),
            Encoding.UTF8,
            "application/json");

        using var response = await httpClient.SendAsync(message, cancellationToken);
        var raw = await response.Content.ReadAsStringAsync(cancellationToken);
        using var doc = JsonDocument.Parse(raw);
        return TryGetString(doc.RootElement, "token")
            ?? TryGetNested(doc.RootElement, "data", "token");
    }

    private static string BuildCheckoutUrl(TelebirrCredentials credentials, string prepayId, string nonce, string timestamp)
    {
        var raw = credentials.WebBaseUrl.TrimEnd('?', '&');
        var query = $"appid={Uri.EscapeDataString(credentials.MerchantAppId)}"
            + $"&merch_code={Uri.EscapeDataString(credentials.MerchantCode)}"
            + $"&nonce_str={Uri.EscapeDataString(nonce)}"
            + $"&prepay_id={Uri.EscapeDataString(prepayId)}"
            + $"&timestamp={Uri.EscapeDataString(timestamp)}";

        // Sign the checkout query fields
        var signPayload = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["appid"] = credentials.MerchantAppId,
            ["merch_code"] = credentials.MerchantCode,
            ["nonce_str"] = nonce,
            ["prepay_id"] = prepayId,
            ["timestamp"] = timestamp,
        };
        var signBase = string.Join('&', signPayload.Select(kv => $"{kv.Key}={kv.Value}"));
        var sign = SignRaw(signBase, credentials.PrivateKeyPem);
        return $"{raw}?{query}&sign={Uri.EscapeDataString(sign)}&sign_type=SHA256WithRSA";
    }

    private static string Sign(Dictionary<string, object?> body, string privateKeyPem)
    {
        var flat = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var (key, value) in body)
        {
            if (value is null || key is "sign" or "sign_type")
            {
                continue;
            }

            if (value is Dictionary<string, object?> nested)
            {
                flat[key] = JsonSerializer.Serialize(nested);
            }
            else
            {
                flat[key] = Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
            }
        }

        var signBase = string.Join('&', flat.Select(kv => $"{kv.Key}={kv.Value}"));
        return SignRaw(signBase, privateKeyPem);
    }

    private static string SignRaw(string data, string privateKeyPem)
    {
        using var rsa = RSA.Create();
        rsa.ImportFromPem(privateKeyPem.AsSpan());
        var signature = rsa.SignData(Encoding.UTF8.GetBytes(data), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        return Convert.ToBase64String(signature);
    }

    private static string Combine(string baseUrl, string path) =>
        $"{baseUrl.TrimEnd('/')}{path}";

    private static string? TryGetString(JsonElement element, string name) =>
        element.TryGetProperty(name, out var prop) && prop.ValueKind == JsonValueKind.String
            ? prop.GetString()
            : null;

    private static string? TryGetNested(JsonElement element, string parent, string name)
    {
        if (!element.TryGetProperty(parent, out var child) || child.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        return TryGetString(child, name);
    }
}
