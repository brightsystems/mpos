using MposApi.Application.Abstractions;
using MposApi.Application.Abstractions.Auth;
using MposApi.Application.Abstractions.Persistence;
using MposApi.Application.Common;
using MposApi.Contracts.Auth;
using MposApi.Contracts.Members;
using MposApi.Domain.Entities;
using MposApi.Domain.Enums;
using System.Text.Json;

namespace MposApi.Application.Services;

public sealed class MemberService(
    IUserRepository userRepository,
    IBranchRepository branchRepository,
    IMembershipRepository membershipRepository,
    IShiftTokenStore shiftTokenStore,
    IUnitOfWork unitOfWork) : IMemberService
{
    public async Task<Result<MemberResponse>> AssignOrganizationMemberAsync(Guid userId, Guid organizationId, AssignOrganizationMemberRequest request, CancellationToken cancellationToken = default)
    {
        var actor = await membershipRepository.GetOrganizationMemberAsync(organizationId, userId, cancellationToken);

        if (actor is null || actor.Role is not (OrganizationRole.Owner or OrganizationRole.OrgAdmin))
        {
            return Result<MemberResponse>.Failure("Insufficient permissions.");
        }

        if (!Enum.TryParse<OrganizationRole>(request.Role, true, out var role) || role == OrganizationRole.Owner)
        {
            return Result<MemberResponse>.Failure("Invalid organization role.");
        }

        var phone = PhoneNormalizer.Normalize(request.Phone);
        var memberUser = await userRepository.GetByPhoneAsync(phone, cancellationToken);

        if (memberUser is null)
        {
            memberUser = await userRepository.CreateAsync(new User
            {
                Id = Guid.NewGuid(),
                Phone = phone,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
            }, cancellationToken);
        }

        var existing = await membershipRepository.GetOrganizationMemberAsync(organizationId, memberUser.Id, cancellationToken);

        if (existing is not null)
        {
            existing.Role = role;
            existing.IsActive = true;
            existing.UpdatedAt = DateTime.UtcNow;
        }
        else
        {
            await membershipRepository.AddOrganizationMemberAsync(new OrganizationMember
            {
                Id = Guid.NewGuid(),
                OrganizationId = organizationId,
                UserId = memberUser.Id,
                Role = role,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                CreatedById = userId,
            }, cancellationToken);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<MemberResponse>.Success(new MemberResponse(memberUser.Id, memberUser.Phone, memberUser.FullName, role.ToString(), true));
    }

    public async Task<Result<MemberResponse>> AssignBranchMemberAsync(Guid userId, Guid branchId, AssignBranchMemberRequest request, CancellationToken cancellationToken = default)
    {
        var branch = await branchRepository.GetByIdAsync(branchId, cancellationToken);

        if (branch is null)
        {
            return Result<MemberResponse>.Failure("Branch not found.");
        }

        var branchActor = await membershipRepository.GetBranchMemberAsync(branchId, userId, cancellationToken);
        var orgActor = await membershipRepository.GetOrganizationMemberAsync(branch.OrganizationId, userId, cancellationToken);

        var canAssign = branchActor?.Role == BranchRole.BranchManager
            || orgActor?.Role is OrganizationRole.Owner or OrganizationRole.OrgAdmin;

        if (!canAssign)
        {
            return Result<MemberResponse>.Failure("Insufficient permissions.");
        }

        if (!Enum.TryParse<BranchRole>(request.Role, true, out var role))
        {
            return Result<MemberResponse>.Failure("Invalid branch role.");
        }

        var phone = PhoneNormalizer.Normalize(request.Phone);
        var memberUser = await userRepository.GetByPhoneAsync(phone, cancellationToken);

        if (memberUser is null)
        {
            memberUser = await userRepository.CreateAsync(new User
            {
                Id = Guid.NewGuid(),
                Phone = phone,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
            }, cancellationToken);
        }

        var existing = await membershipRepository.GetBranchMemberAsync(branchId, memberUser.Id, cancellationToken);

        if (existing is not null)
        {
            existing.Role = role;
            existing.IsActive = true;
            existing.UpdatedAt = DateTime.UtcNow;
        }
        else
        {
            await membershipRepository.AddBranchMemberAsync(new BranchMember
            {
                Id = Guid.NewGuid(),
                BranchId = branchId,
                UserId = memberUser.Id,
                Role = role,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                CreatedById = userId,
            }, cancellationToken);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<MemberResponse>.Success(new MemberResponse(memberUser.Id, memberUser.Phone, memberUser.FullName, role.ToString(), true));
    }

    public async Task<Result<IReadOnlyList<MemberResponse>>> GetBranchMembersAsync(
        Guid userId,
        Guid branchId,
        CancellationToken cancellationToken = default)
    {
        if (!await branchRepository.UserHasAccessAsync(userId, branchId, cancellationToken))
        {
            return Result<IReadOnlyList<MemberResponse>>.Failure("Branch not found or access denied.");
        }

        var members = await membershipRepository.GetBranchMembersAsync(branchId, cancellationToken);

        return Result<IReadOnlyList<MemberResponse>>.Success(members
            .Select(x => new MemberResponse(x.UserId, x.User.Phone, x.User.FullName, x.Role.ToString(), x.IsActive))
            .ToList());
    }

    public async Task<Result<ShiftQrResponseDto>> GenerateShiftQrAsync(
        Guid userId,
        Guid branchId,
        Guid memberUserId,
        CancellationToken cancellationToken = default)
    {
        var branch = await branchRepository.GetByIdAsync(branchId, cancellationToken);

        if (branch is null)
        {
            return Result<ShiftQrResponseDto>.Failure("Branch not found.");
        }

        var branchActor = await membershipRepository.GetBranchMemberAsync(branchId, userId, cancellationToken);
        var orgActor = await membershipRepository.GetOrganizationMemberAsync(branch.OrganizationId, userId, cancellationToken);

        var canManage = branchActor?.Role == BranchRole.BranchManager
            || orgActor?.Role is OrganizationRole.Owner or OrganizationRole.OrgAdmin;

        if (!canManage)
        {
            return Result<ShiftQrResponseDto>.Failure("Insufficient permissions.");
        }

        var member = await membershipRepository.GetBranchMemberAsync(branchId, memberUserId, cancellationToken);

        if (member is null || member.Role is not (BranchRole.Waiter or BranchRole.Cashier))
        {
            return Result<ShiftQrResponseDto>.Failure("Shift QR can only be generated for waiters or cashiers.");
        }

        var token = SecurityHelpers.GenerateShiftToken();
        var tokenHash = SecurityHelpers.HashShiftToken(token);
        var expiresAt = GetShiftQrExpiresAt();
        var entry = new ShiftTokenEntry(branchId, memberUserId, branch.OrganizationId, expiresAt);

        await shiftTokenStore.StoreAsync(tokenHash, entry, cancellationToken);

        var qrPayload = JsonSerializer.Serialize(new
        {
            type = "mpos_shift",
            v = 1,
            token,
        });

        return Result<ShiftQrResponseDto>.Success(new ShiftQrResponseDto(
            branchId,
            memberUserId,
            qrPayload,
            expiresAt,
            member.User.FullName ?? member.User.Phone,
            member.Role.ToString()));
    }

    private DateTime GetShiftQrExpiresAt()
    {
        var ethiopiaOffset = TimeSpan.FromHours(3);
        var localNow = DateTime.UtcNow.Add(ethiopiaOffset);
        var localEnd = localNow.Date.AddDays(1).AddSeconds(-1);

        return localEnd.Subtract(ethiopiaOffset);
    }
}
