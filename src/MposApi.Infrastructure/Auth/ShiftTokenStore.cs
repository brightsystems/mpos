using System.Text.Json;
using MposApi.Application.Abstractions.Auth;
using Microsoft.Extensions.Caching.Distributed;

namespace MposApi.Infrastructure.Auth;

public sealed class DistributedShiftTokenStore(IDistributedCache cache) : IShiftTokenStore
{
    private static string TokenKey(string hash) => $"shift:tok:{hash}";

    private static string MemberKey(Guid branchId, Guid userId) => $"shift:member:{branchId}:{userId}";

    public async Task StoreAsync(string tokenHash, ShiftTokenEntry entry, CancellationToken cancellationToken = default)
    {
        await RemoveMemberTokenAsync(entry.BranchId, entry.UserId, cancellationToken);

        var json = JsonSerializer.Serialize(entry);
        var ttl = entry.ExpiresAt - DateTime.UtcNow;

        if (ttl <= TimeSpan.Zero)
        {
            return;
        }

        var options = new DistributedCacheEntryOptions
        {
            AbsoluteExpiration = entry.ExpiresAt,
        };

        await cache.SetStringAsync(TokenKey(tokenHash), json, options, cancellationToken);
        await cache.SetStringAsync(MemberKey(entry.BranchId, entry.UserId), tokenHash, options, cancellationToken);
    }

    public async Task<ShiftTokenEntry?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default)
    {
        var json = await cache.GetStringAsync(TokenKey(tokenHash), cancellationToken);

        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        var entry = JsonSerializer.Deserialize<ShiftTokenEntry>(json);

        if (entry is null || entry.ExpiresAt <= DateTime.UtcNow)
        {
            return null;
        }

        return entry;
    }

    public async Task RemoveMemberTokenAsync(Guid branchId, Guid userId, CancellationToken cancellationToken = default)
    {
        var existingHash = await cache.GetStringAsync(MemberKey(branchId, userId), cancellationToken);

        if (!string.IsNullOrWhiteSpace(existingHash))
        {
            await cache.RemoveAsync(TokenKey(existingHash), cancellationToken);
        }

        await cache.RemoveAsync(MemberKey(branchId, userId), cancellationToken);
    }
}
