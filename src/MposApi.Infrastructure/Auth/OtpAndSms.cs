using System.Text.Json;
using MposApi.Application.Abstractions.Auth;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;

namespace MposApi.Infrastructure.Auth;

public sealed class DistributedOtpStore(IDistributedCache cache) : IOtpStore
{
    private static string Key(Guid requestId) => $"otp:{requestId}";

    public async Task StoreAsync(Guid requestId, string phone, string codeHash, TimeSpan ttl, CancellationToken cancellationToken = default)
    {
        var payload = new OtpCacheEntry(phone, codeHash, 0, DateTime.UtcNow.Add(ttl));
        var bytes = JsonSerializer.SerializeToUtf8Bytes(payload);

        await cache.SetAsync(Key(requestId), bytes, new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = ttl,
        }, cancellationToken);
    }

    public async Task<OtpEntry?> GetAsync(Guid requestId, CancellationToken cancellationToken = default)
    {
        var bytes = await cache.GetAsync(Key(requestId), cancellationToken);

        if (bytes is null)
        {
            return null;
        }

        var payload = JsonSerializer.Deserialize<OtpCacheEntry>(bytes);

        if (payload is null)
        {
            return null;
        }

        return new OtpEntry(payload.Phone, payload.CodeHash, payload.Attempts, payload.ExpiresAt);
    }

    public Task RemoveAsync(Guid requestId, CancellationToken cancellationToken = default) =>
        cache.RemoveAsync(Key(requestId), cancellationToken);

    public async Task IncrementAttemptsAsync(Guid requestId, CancellationToken cancellationToken = default)
    {
        var entry = await GetAsync(requestId, cancellationToken);

        if (entry is null)
        {
            return;
        }

        var payload = new OtpCacheEntry(entry.Phone, entry.CodeHash, entry.Attempts + 1, entry.ExpiresAt);
        var ttl = entry.ExpiresAt - DateTime.UtcNow;

        if (ttl <= TimeSpan.Zero)
        {
            return;
        }

        await cache.SetAsync(Key(requestId), JsonSerializer.SerializeToUtf8Bytes(payload), new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = ttl,
        }, cancellationToken);
    }

    private sealed record OtpCacheEntry(string Phone, string CodeHash, int Attempts, DateTime ExpiresAt);
}

public sealed class DistributedTokenBlocklist(IDistributedCache cache) : ITokenBlocklist
{
    private static string Key(string jti) => $"blocklist:{jti}";

    public Task BlockAsync(string jti, TimeSpan ttl, CancellationToken cancellationToken = default) =>
        cache.SetStringAsync(Key(jti), "1", new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = ttl,
        }, cancellationToken);

    public async Task<bool> IsBlockedAsync(string jti, CancellationToken cancellationToken = default)
    {
        var value = await cache.GetStringAsync(Key(jti), cancellationToken);

        return value is not null;
    }
}

public sealed class ConsoleSmsProvider(ILogger<ConsoleSmsProvider> logger) : ISmsProvider
{
    public Task SendOtpAsync(string phone, string code, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("OTP for {Phone}: {Code}", phone, code);

        return Task.CompletedTask;
    }
}
