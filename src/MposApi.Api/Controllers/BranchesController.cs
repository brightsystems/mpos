using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MposApi.Api.Extensions;
using MposApi.Application.Abstractions;
using MposApi.Contracts.Branches;

namespace MposApi.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/v1")]
public sealed class BranchesController(
    IBranchService branchService,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpPost("organizations/{organizationId:guid}/branches")]
    public async Task<IResult> Create(
        Guid organizationId,
        [FromBody] CreateBranchRequest request,
        [FromServices] IValidator<CreateBranchRequest> validator,
        CancellationToken cancellationToken)
    {
        var validationResult = await validator.ValidateRequestAsync(request, cancellationToken);

        if (validationResult is not null)
        {
            return validationResult;
        }

        return (await branchService.CreateAsync(currentUser.UserId, organizationId, request, cancellationToken)).ToHttpResult();
    }

    [HttpGet("organizations/{organizationId:guid}/branches")]
    public async Task<IResult> GetByOrganization(Guid organizationId, CancellationToken cancellationToken) =>
        (await branchService.GetByOrganizationAsync(currentUser.UserId, organizationId, cancellationToken)).ToHttpResult();

    [HttpGet("branches/{branchId:guid}")]
    public async Task<IResult> GetById(Guid branchId, CancellationToken cancellationToken) =>
        (await branchService.GetByIdAsync(currentUser.UserId, branchId, cancellationToken)).ToHttpResult();

    [HttpPut("branches/{branchId:guid}")]
    public async Task<IResult> Update(
        Guid branchId,
        [FromBody] UpdateBranchRequest request,
        CancellationToken cancellationToken) =>
        (await branchService.UpdateAsync(currentUser.UserId, branchId, request, cancellationToken)).ToHttpResult();

    [HttpPut("branches/{branchId:guid}/bank-account")]
    public async Task<IResult> UpsertBankAccount(
        Guid branchId,
        [FromBody] UpsertBranchBankAccountRequest request,
        CancellationToken cancellationToken) =>
        (await branchService.UpsertBankAccountAsync(currentUser.UserId, branchId, request, cancellationToken)).ToHttpResult();
}

[Authorize]
[ApiController]
[Route("api/v1")]
public sealed class MembersController(
    IMemberService memberService,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpPost("organizations/{organizationId:guid}/members")]
    public async Task<IResult> AssignOrganizationMember(
        Guid organizationId,
        [FromBody] Contracts.Members.AssignOrganizationMemberRequest request,
        [FromServices] IValidator<Contracts.Members.AssignOrganizationMemberRequest> validator,
        CancellationToken cancellationToken)
    {
        var validationResult = await validator.ValidateRequestAsync(request, cancellationToken);

        if (validationResult is not null)
        {
            return validationResult;
        }

        return (await memberService.AssignOrganizationMemberAsync(currentUser.UserId, organizationId, request, cancellationToken)).ToHttpResult();
    }

    [HttpPost("branches/{branchId:guid}/members")]
    public async Task<IResult> AssignBranchMember(
        Guid branchId,
        [FromBody] Contracts.Members.AssignBranchMemberRequest request,
        [FromServices] IValidator<Contracts.Members.AssignBranchMemberRequest> validator,
        CancellationToken cancellationToken)
    {
        var validationResult = await validator.ValidateRequestAsync(request, cancellationToken);

        if (validationResult is not null)
        {
            return validationResult;
        }

        return (await memberService.AssignBranchMemberAsync(currentUser.UserId, branchId, request, cancellationToken)).ToHttpResult();
    }

    [HttpGet("branches/{branchId:guid}/members")]
    public async Task<IResult> GetBranchMembers(Guid branchId, CancellationToken cancellationToken) =>
        (await memberService.GetBranchMembersAsync(currentUser.UserId, branchId, cancellationToken)).ToHttpResult();

    [HttpPost("branches/{branchId:guid}/members/{memberUserId:guid}/shift-qr")]
    public async Task<IResult> GenerateShiftQr(
        Guid branchId,
        Guid memberUserId,
        CancellationToken cancellationToken) =>
        (await memberService.GenerateShiftQrAsync(currentUser.UserId, branchId, memberUserId, cancellationToken)).ToHttpResult();
}
