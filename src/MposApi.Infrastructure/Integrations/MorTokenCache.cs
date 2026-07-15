using MposApi.Application.Abstractions.Integrations;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;

namespace MposApi.Infrastructure.Integrations;

public sealed class MorTokenCache(IDistributedCache cache) : IMorTokenCache
{
    private static string AccessKey(Guid orgId) => $"mor:access:{orgId}";

    private static string RefreshKey(Guid orgId) => $"mor:refresh:{orgId}";

    public Task<string?> GetAccessTokenAsync(Guid organizationId, CancellationToken cancellationToken = default) =>
        cache.GetStringAsync(AccessKey(organizationId), cancellationToken);

    public Task SetAccessTokenAsync(Guid organizationId, string accessToken, TimeSpan ttl, CancellationToken cancellationToken = default) =>
        cache.SetStringAsync(AccessKey(organizationId), accessToken, new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = ttl,
        }, cancellationToken);

    public Task<string?> GetRefreshTokenAsync(Guid organizationId, CancellationToken cancellationToken = default) =>
        cache.GetStringAsync(RefreshKey(organizationId), cancellationToken);

    public Task SetRefreshTokenAsync(Guid organizationId, string refreshToken, CancellationToken cancellationToken = default) =>
        cache.SetStringAsync(RefreshKey(organizationId), refreshToken, new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromDays(7),
        }, cancellationToken);
}

public sealed class InvoiceNotifier(ILogger<InvoiceNotifier> logger) : IInvoiceNotifier
{
    public Task SendInvoiceLinkAsync(string phone, string orderNumber, string? irn, string? invoiceUrl, CancellationToken cancellationToken = default)
    {
        logger.LogInformation(
            "Invoice SMS to {Phone}: Order {OrderNumber}, IRN {Irn}, Link {Url}",
            phone,
            orderNumber,
            irn,
            invoiceUrl);

        return Task.CompletedTask;
    }
}
