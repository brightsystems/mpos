using System.Security.Cryptography;
using System.Text;
using MposApi.Application.Options;
using Microsoft.Extensions.Options;

namespace MposApi.Api.Middleware;

/// <summary>
/// Requires X-App-Id and X-App-Secret for all API calls except payment webhooks and Development docs/dev tools.
/// </summary>
public sealed class AppClientMiddleware(RequestDelegate next, IOptions<List<ClientAppOptions>> clientApps)
{
    public const string AppIdHeader = "X-App-Id";
    public const string AppSecretHeader = "X-App-Secret";

    public async Task InvokeAsync(HttpContext context)
    {
        if (IsExempt(context))
        {
            await next(context);
            return;
        }

        if (!context.Request.Headers.TryGetValue(AppIdHeader, out var appIdValues) ||
            !context.Request.Headers.TryGetValue(AppSecretHeader, out var secretValues))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new { success = false, message = "Missing app credentials." });
            return;
        }

        var appId = appIdValues.ToString();
        var secret = secretValues.ToString();
        var apps = clientApps.Value ?? [];
        var match = apps.FirstOrDefault(a =>
            string.Equals(a.Id, appId, StringComparison.Ordinal) &&
            SecretsEqual(a.Secret, secret));

        if (match is null)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new { success = false, message = "Invalid app credentials." });
            return;
        }

        context.Items["ClientAppId"] = match.Id;
        await next(context);
    }

    private static bool IsExempt(HttpContext context)
    {
        var path = context.Request.Path.Value ?? string.Empty;

        if (path.StartsWith("/api/v1/webhooks/", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var env = context.RequestServices.GetRequiredService<IHostEnvironment>();

        if (!env.IsDevelopment())
        {
            return false;
        }

        return path.StartsWith("/openapi", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/scalar", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/api/v1/dev/", StringComparison.OrdinalIgnoreCase);
    }

    private static bool SecretsEqual(string expected, string actual)
    {
        if (string.IsNullOrEmpty(expected) || string.IsNullOrEmpty(actual))
        {
            return false;
        }

        var expectedBytes = Encoding.UTF8.GetBytes(expected);
        var actualBytes = Encoding.UTF8.GetBytes(actual);

        if (expectedBytes.Length != actualBytes.Length)
        {
            // Still compare to avoid leaking length timing as much as possible for equal-length secrets.
            return false;
        }

        return CryptographicOperations.FixedTimeEquals(expectedBytes, actualBytes);
    }
}
