using MposApi.Application.Abstractions;
using MposApi.Application.Abstractions.Auth;
using MposApi.Application.Abstractions.Persistence;
using MposApi.Application.Common;
using MposApi.Contracts.Auth;
using MposApi.Domain.Entities;
using MposApi.Domain.Enums;
using Microsoft.Extensions.Configuration;

namespace MposApi.Application.Services;

public sealed class AuthService(
    IUserRepository userRepository,
    IRefreshTokenRepository refreshTokenRepository,
    IMembershipRepository membershipRepository,
    IImpersonationAuditRepository impersonationAuditRepository,
    IOtpStore otpStore,
    IShiftTokenStore shiftTokenStore,
    ITokenService tokenService,
    ISmsProvider smsProvider,
    IUnitOfWork unitOfWork,
    IConfiguration configuration) : IAuthService
{
    private const int MaxOtpAttempts = 5;
    private static readonly TimeSpan OtpTtl = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan RefreshTtl = TimeSpan.FromDays(30);

    public async Task<Result<OtpRequestResponseDto>> RequestOtpAsync(OtpRequestDto request, CancellationToken cancellationToken = default)
    {
        var phone = PhoneNormalizer.Normalize(request.Phone);
        var code = SecurityHelpers.GenerateOtpCode();
        var requestId = Guid.NewGuid();

        await otpStore.StoreAsync(requestId, phone, SecurityHelpers.HashOtp(code), OtpTtl, cancellationToken);
        await smsProvider.SendOtpAsync(phone, code, cancellationToken);

        var exposeDevOtp = configuration.GetValue("Auth:ExposeDevOtp", false);

        return Result<OtpRequestResponseDto>.Success(new OtpRequestResponseDto(
            requestId,
            (int)OtpTtl.TotalSeconds,
            exposeDevOtp ? code : null));
    }

    public async Task<Result<AuthTokensResponseDto>> VerifyOtpAsync(OtpVerifyRequestDto request, CancellationToken cancellationToken = default)
    {
        var entry = await otpStore.GetAsync(request.RequestId, cancellationToken);

        if (entry is null || entry.ExpiresAt <= DateTime.UtcNow)
        {
            return Result<AuthTokensResponseDto>.Failure("OTP expired or invalid.");
        }

        if (entry.Attempts >= MaxOtpAttempts)
        {
            return Result<AuthTokensResponseDto>.Failure("Too many invalid attempts.");
        }

        if (!SecurityHelpers.VerifyOtp(request.Code, entry.CodeHash))
        {
            await otpStore.IncrementAttemptsAsync(request.RequestId, cancellationToken);

            return Result<AuthTokensResponseDto>.Failure("Invalid OTP code.");
        }

        await otpStore.RemoveAsync(request.RequestId, cancellationToken);

        var user = await userRepository.GetByPhoneAsync(entry.Phone, cancellationToken);

        if (user is null)
        {
            user = await userRepository.CreateAsync(new User
            {
                Id = Guid.NewGuid(),
                Phone = entry.Phone,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
            }, cancellationToken);

            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return await IssueTokensAsync(user, request.DeviceId, request.DeviceName, cancellationToken);
    }

    public async Task<Result<AuthTokensResponseDto>> RefreshTokenAsync(RefreshTokenRequestDto request, CancellationToken cancellationToken = default)
    {
        var hash = tokenService.HashToken(request.RefreshToken);
        var existing = await refreshTokenRepository.GetActiveByTokenHashAsync(hash, cancellationToken);

        if (existing is null || !existing.IsActive)
        {
            return Result<AuthTokensResponseDto>.Failure("Invalid or expired refresh token.");
        }

        if (!string.Equals(existing.DeviceId, request.DeviceId, StringComparison.Ordinal))
        {
            await refreshTokenRepository.RevokeAllForUserAsync(existing.UserId, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            return Result<AuthTokensResponseDto>.Failure("Refresh token reuse detected. All sessions revoked.");
        }

        existing.RevokedAt = DateTime.UtcNow;
        existing.UpdatedAt = DateTime.UtcNow;

        var user = existing.User ?? await userRepository.GetByIdAsync(existing.UserId, cancellationToken);

        if (user is null)
        {
            return Result<AuthTokensResponseDto>.Failure("User not found.");
        }

        var tokens = await IssueTokensAsync(user, request.DeviceId, existing.DeviceName, cancellationToken, existing.Id);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return tokens;
    }

    public async Task<Result> RevokeSessionAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken = default)
    {
        var token = await refreshTokenRepository.GetByIdAsync(sessionId, cancellationToken);

        if (token is null || token.UserId != userId)
        {
            return Result.Failure("Session not found.");
        }

        token.RevokedAt = DateTime.UtcNow;
        token.UpdatedAt = DateTime.UtcNow;
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    public async Task<Result> RevokeAllSessionsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        await refreshTokenRepository.RevokeAllForUserAsync(userId, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    public async Task<Result<IReadOnlyList<SessionResponseDto>>> GetSessionsAsync(Guid userId, string? currentSessionId, CancellationToken cancellationToken = default)
    {
        var sessions = await refreshTokenRepository.GetActiveByUserIdAsync(userId, cancellationToken);

        var response = sessions
            .Select(x => new SessionResponseDto(
                x.Id,
                x.DeviceId,
                x.DeviceName,
                x.CreatedAt,
                x.ExpiresAt,
                currentSessionId is not null && x.Id.ToString() == currentSessionId))
            .ToList();

        return Result<IReadOnlyList<SessionResponseDto>>.Success(response);
    }

    public async Task<Result<ImpersonationResponseDto>> ImpersonateAsync(Guid adminUserId, ImpersonateRequestDto request, string? ipAddress, CancellationToken cancellationToken = default)
    {
        var admin = await userRepository.GetByIdAsync(adminUserId, cancellationToken);

        if (admin is null || !admin.IsPlatformAdmin)
        {
            return Result<ImpersonationResponseDto>.Failure("Only platform admins can impersonate users.");
        }

        var target = await userRepository.GetByIdAsync(request.TargetUserId, cancellationToken);

        if (target is null)
        {
            return Result<ImpersonationResponseDto>.Failure("Target user not found.");
        }

        if (target.IsPlatformAdmin)
        {
            return Result<ImpersonationResponseDto>.Failure("Cannot impersonate another platform admin.");
        }

        var expiresAt = DateTime.UtcNow.AddMinutes(request.DurationMinutes);
        var memberships = await membershipRepository.GetMembershipSummariesAsync(target.Id, cancellationToken);
        var roles = BuildRoles(memberships);
        var permissions = BuildPermissions(memberships);
        var sessionId = Guid.NewGuid().ToString();

        var accessToken = tokenService.GenerateAccessToken(new TokenUserContext(
            target.Id,
            sessionId,
            memberships.FirstOrDefault()?.OrganizationId,
            memberships.FirstOrDefault()?.BranchId,
            target.IsPlatformAdmin,
            roles,
            permissions,
            true,
            adminUserId));

        await impersonationAuditRepository.AddAsync(new ImpersonationAuditLog
        {
            Id = Guid.NewGuid(),
            AdminUserId = adminUserId,
            TargetUserId = target.Id,
            Reason = request.Reason,
            StartedAt = DateTime.UtcNow,
            ExpiresAt = expiresAt,
            IpAddress = ipAddress,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        }, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<ImpersonationResponseDto>.Success(new ImpersonationResponseDto(
            accessToken,
            request.DurationMinutes * 60,
            MapUser(target),
            expiresAt));
    }

    public async Task<Result<AuthTokensResponseDto>> ShiftLoginAsync(
        ShiftLoginRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Token))
        {
            return Result<AuthTokensResponseDto>.Failure("Shift token is required.");
        }

        var tokenHash = SecurityHelpers.HashShiftToken(request.Token.Trim());
        var entry = await shiftTokenStore.GetByTokenHashAsync(tokenHash, cancellationToken);

        if (entry is null)
        {
            return Result<AuthTokensResponseDto>.Failure("Invalid or expired shift QR code.");
        }

        var member = await membershipRepository.GetBranchMemberAsync(entry.BranchId, entry.UserId, cancellationToken);

        if (member is null || member.Role is not (BranchRole.Waiter or BranchRole.Cashier))
        {
            return Result<AuthTokensResponseDto>.Failure("Shift login is only available for active floor staff.");
        }

        var user = member.User ?? await userRepository.GetByIdAsync(entry.UserId, cancellationToken);

        if (user is null)
        {
            return Result<AuthTokensResponseDto>.Failure("User not found.");
        }

        return await IssueShiftTokensAsync(user, member, member.Branch, request.DeviceId, request.DeviceName, cancellationToken);
    }

    private async Task<Result<AuthTokensResponseDto>> IssueShiftTokensAsync(
        User user,
        BranchMember member,
        Branch branch,
        string deviceId,
        string? deviceName,
        CancellationToken cancellationToken)
    {
        var roles = new List<string> { member.Role.ToString() };
        var permissions = PermissionResolver.ResolveBranchPermissions(member.Role.ToString());
        var refreshTokenValue = tokenService.GenerateRefreshToken();
        var refreshExpiresAt = GetShiftRefreshExpiresAt();
        var refreshEntity = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TokenHash = tokenService.HashToken(refreshTokenValue),
            DeviceId = deviceId,
            DeviceName = deviceName,
            ExpiresAt = refreshExpiresAt,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        };

        await refreshTokenRepository.AddAsync(refreshEntity, cancellationToken);

        var accessToken = tokenService.GenerateAccessToken(new TokenUserContext(
            user.Id,
            refreshEntity.Id.ToString(),
            branch.OrganizationId,
            member.BranchId,
            user.IsPlatformAdmin,
            roles,
            permissions));

        var expiresIn = configuration.GetValue("Jwt:AccessTokenMinutes", 30) * 60;
        var membership = new MembershipSummary(
            branch.OrganizationId,
            branch.Organization?.Name ?? string.Empty,
            null,
            member.BranchId,
            branch.Name,
            member.Role.ToString());

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<AuthTokensResponseDto>.Success(new AuthTokensResponseDto(
            accessToken,
            refreshTokenValue,
            expiresIn,
            MapUser(user),
            [MapMembership(membership)]));
    }

    private DateTime GetShiftRefreshExpiresAt()
    {
        var ethiopiaOffset = TimeSpan.FromHours(3);
        var localNow = DateTime.UtcNow.Add(ethiopiaOffset);
        var localEnd = localNow.Date.AddDays(1).AddSeconds(-1);

        return localEnd.Subtract(ethiopiaOffset);
    }

    private async Task<Result<AuthTokensResponseDto>> IssueTokensAsync(
        User user,
        string deviceId,
        string? deviceName,
        CancellationToken cancellationToken,
        Guid? replacedTokenId = null)
    {
        var memberships = await membershipRepository.GetMembershipSummariesAsync(user.Id, cancellationToken);
        var roles = BuildRoles(memberships);
        var permissions = BuildPermissions(memberships);
        var refreshTokenValue = tokenService.GenerateRefreshToken();
        var refreshEntity = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TokenHash = tokenService.HashToken(refreshTokenValue),
            DeviceId = deviceId,
            DeviceName = deviceName,
            ExpiresAt = DateTime.UtcNow.Add(RefreshTtl),
            ReplacedByTokenId = replacedTokenId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        };

        await refreshTokenRepository.AddAsync(refreshEntity, cancellationToken);

        var accessToken = tokenService.GenerateAccessToken(new TokenUserContext(
            user.Id,
            refreshEntity.Id.ToString(),
            memberships.FirstOrDefault()?.OrganizationId,
            memberships.FirstOrDefault()?.BranchId,
            user.IsPlatformAdmin,
            roles,
            permissions));

        var expiresIn = configuration.GetValue("Jwt:AccessTokenMinutes", 30) * 60;

        return Result<AuthTokensResponseDto>.Success(new AuthTokensResponseDto(
            accessToken,
            refreshTokenValue,
            expiresIn,
            MapUser(user),
            memberships.Select(MapMembership).ToList()));
    }

    private static UserProfileDto MapUser(User user) =>
        new(user.Id, user.Phone, user.Email, user.FullName, user.IsPlatformAdmin);

    private static MembershipSummaryDto MapMembership(MembershipSummary summary) =>
        new(summary.OrganizationId, summary.OrganizationName, summary.OrganizationRole, summary.BranchId, summary.BranchName, summary.BranchRole);

    private static IReadOnlyList<string> BuildRoles(IReadOnlyList<MembershipSummary> memberships)
    {
        var roles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var membership in memberships)
        {
            if (membership.OrganizationRole is not null)
            {
                roles.Add(membership.OrganizationRole);
            }

            if (membership.BranchRole is not null)
            {
                roles.Add(membership.BranchRole);
            }
        }

        return roles.ToList();
    }

    private static IReadOnlyList<string> BuildPermissions(IReadOnlyList<MembershipSummary> memberships)
    {
        var permissions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var membership in memberships)
        {
            if (membership.OrganizationRole is not null)
            {
                foreach (var permission in PermissionResolver.ResolveOrganizationPermissions(membership.OrganizationRole))
                {
                    permissions.Add(permission);
                }
            }

            if (membership.BranchRole is not null)
            {
                foreach (var permission in PermissionResolver.ResolveBranchPermissions(membership.BranchRole))
                {
                    permissions.Add(permission);
                }
            }
        }

        return permissions.ToList();
    }
}
