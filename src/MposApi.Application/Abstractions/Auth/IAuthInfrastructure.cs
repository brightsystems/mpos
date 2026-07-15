namespace MposApi.Application.Abstractions.Auth;

public interface IOtpStore
{
    Task StoreAsync(Guid requestId, string phone, string codeHash, TimeSpan ttl, CancellationToken cancellationToken = default);

    Task<OtpEntry?> GetAsync(Guid requestId, CancellationToken cancellationToken = default);

    Task RemoveAsync(Guid requestId, CancellationToken cancellationToken = default);

    Task IncrementAttemptsAsync(Guid requestId, CancellationToken cancellationToken = default);
}

public sealed record OtpEntry(string Phone, string CodeHash, int Attempts, DateTime ExpiresAt);

public interface ITokenService
{
    string GenerateAccessToken(TokenUserContext context);

    string GenerateRefreshToken();

    string HashToken(string token);

    Guid? ValidateAccessToken(string token);
}

public sealed record TokenUserContext(
    Guid UserId,
    string SessionId,
    Guid? OrganizationId,
    Guid? BranchId,
    bool IsPlatformAdmin,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permissions,
    bool IsImpersonating = false,
    Guid? ImpersonatorId = null);

public interface ISmsProvider
{
    Task SendOtpAsync(string phone, string code, CancellationToken cancellationToken = default);
}

public interface ITokenBlocklist
{
    Task BlockAsync(string jti, TimeSpan ttl, CancellationToken cancellationToken = default);

    Task<bool> IsBlockedAsync(string jti, CancellationToken cancellationToken = default);
}

public interface IShiftTokenStore
{
    Task StoreAsync(string tokenHash, ShiftTokenEntry entry, CancellationToken cancellationToken = default);

    Task<ShiftTokenEntry?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default);

    Task RemoveMemberTokenAsync(Guid branchId, Guid userId, CancellationToken cancellationToken = default);
}

public sealed record ShiftTokenEntry(
    Guid BranchId,
    Guid UserId,
    Guid OrganizationId,
    DateTime ExpiresAt);
