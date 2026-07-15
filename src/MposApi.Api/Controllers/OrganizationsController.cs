using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MposApi.Api.Extensions;
using MposApi.Application.Abstractions;
using MposApi.Contracts.Organizations;

namespace MposApi.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/organizations")]
public sealed class OrganizationsController(
    IOrganizationService organizationService,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpPost]
    public async Task<IResult> Create(
        [FromBody] CreateOrganizationRequest request,
        [FromServices] IValidator<CreateOrganizationRequest> validator,
        CancellationToken cancellationToken)
    {
        var validationResult = await validator.ValidateRequestAsync(request, cancellationToken);

        if (validationResult is not null)
        {
            return validationResult;
        }

        return (await organizationService.CreateAsync(currentUser.UserId, request, cancellationToken)).ToHttpResult();
    }

    [HttpGet]
    public async Task<IResult> GetMine(CancellationToken cancellationToken) =>
        (await organizationService.GetMyOrganizationsAsync(currentUser.UserId, cancellationToken)).ToHttpResult();

    [HttpGet("{organizationId:guid}")]
    public async Task<IResult> GetById(Guid organizationId, CancellationToken cancellationToken) =>
        (await organizationService.GetByIdAsync(currentUser.UserId, organizationId, cancellationToken)).ToHttpResult();

    [HttpPut("{organizationId:guid}")]
    public async Task<IResult> Update(
        Guid organizationId,
        [FromBody] UpdateOrganizationRequest request,
        CancellationToken cancellationToken) =>
        (await organizationService.UpdateAsync(currentUser.UserId, organizationId, request, cancellationToken)).ToHttpResult();

    [HttpGet("{organizationId:guid}/bank-account")]
    public async Task<IResult> GetBankAccount(Guid organizationId, CancellationToken cancellationToken) =>
        (await organizationService.GetBankAccountAsync(currentUser.UserId, organizationId, cancellationToken)).ToHttpResult();

    [HttpPut("{organizationId:guid}/bank-account")]
    public async Task<IResult> UpsertBankAccount(
        Guid organizationId,
        [FromBody] UpsertOrganizationBankAccountRequest request,
        CancellationToken cancellationToken) =>
        (await organizationService.UpsertBankAccountAsync(currentUser.UserId, organizationId, request, cancellationToken)).ToHttpResult();
}
