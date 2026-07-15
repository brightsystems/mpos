namespace MposApi.Contracts.Members;

public sealed record AssignOrganizationMemberRequest(
    string Phone,
    string Role);

public sealed record AssignBranchMemberRequest(
    string Phone,
    string Role);

public sealed record MemberResponse(
    Guid UserId,
    string Phone,
    string? FullName,
    string Role,
    bool IsActive);
