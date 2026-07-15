namespace MposApi.Contracts.Auth;

public sealed record OtpRequestDto(string Phone);

public sealed record OtpRequestResponseDto(
    Guid RequestId,
    int ExpiresInSeconds,
    string? DevOtp = null);

public sealed record OtpVerifyRequestDto(
    Guid RequestId,
    string Code,
    string DeviceId,
    string? DeviceName = null);

public sealed record RefreshTokenRequestDto(
    string RefreshToken,
    string DeviceId);

public sealed record RevokeSessionRequestDto(Guid SessionId);

public sealed record AuthTokensResponseDto(
    string AccessToken,
    string RefreshToken,
    int ExpiresInSeconds,
    UserProfileDto User,
    IReadOnlyList<MembershipSummaryDto> Memberships);

public sealed record UserProfileDto(
    Guid Id,
    string Phone,
    string? Email,
    string? FullName,
    bool IsPlatformAdmin);

public sealed record MembershipSummaryDto(
    Guid OrganizationId,
    string OrganizationName,
    string? OrganizationRole,
    Guid? BranchId,
    string? BranchName,
    string? BranchRole);

public sealed record SessionResponseDto(
    Guid Id,
    string DeviceId,
    string? DeviceName,
    DateTime CreatedAt,
    DateTime ExpiresAt,
    bool IsCurrent);

public sealed record ImpersonateRequestDto(
    Guid TargetUserId,
    string Reason,
    int DurationMinutes = 60);

public sealed record ImpersonationResponseDto(
    string AccessToken,
    int ExpiresInSeconds,
    UserProfileDto TargetUser,
    DateTime ExpiresAt);

public sealed record ShiftLoginRequestDto(
    string Token,
    string DeviceId,
    string? DeviceName = null);

public sealed record ShiftQrResponseDto(
    Guid BranchId,
    Guid UserId,
    string QrPayload,
    DateTime ExpiresAt,
    string MemberName,
    string Role);
