using FluentValidation;
using MposApi.Contracts.Auth;
using MposApi.Contracts.Branches;
using MposApi.Contracts.Inventory;
using MposApi.Contracts.Menu;
using MposApi.Contracts.Members;
using MposApi.Contracts.Orders;
using MposApi.Contracts.Organizations;

namespace MposApi.Application.Validators;

public sealed class OtpRequestValidator : AbstractValidator<OtpRequestDto>
{
    public OtpRequestValidator()
    {
        RuleFor(x => x.Phone).NotEmpty().MinimumLength(9).MaximumLength(20);
    }
}

public sealed class OtpVerifyRequestValidator : AbstractValidator<OtpVerifyRequestDto>
{
    public OtpVerifyRequestValidator()
    {
        RuleFor(x => x.RequestId).NotEmpty();
        RuleFor(x => x.Code).NotEmpty().Length(6);
        RuleFor(x => x.DeviceId).NotEmpty().MaximumLength(128);
    }
}

public sealed class CreateOrganizationRequestValidator : AbstractValidator<CreateOrganizationRequest>
{
    public CreateOrganizationRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Tin).NotEmpty().MaximumLength(20);
        RuleFor(x => x.Type).NotEmpty();
    }
}

public sealed class CreateBranchRequestValidator : AbstractValidator<CreateBranchRequest>
{
    public CreateBranchRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
    }
}

public sealed class AssignBranchMemberRequestValidator : AbstractValidator<AssignBranchMemberRequest>
{
    public AssignBranchMemberRequestValidator()
    {
        RuleFor(x => x.Phone).NotEmpty();
        RuleFor(x => x.Role).NotEmpty();
    }
}

public sealed class AssignOrganizationMemberRequestValidator : AbstractValidator<AssignOrganizationMemberRequest>
{
    public AssignOrganizationMemberRequestValidator()
    {
        RuleFor(x => x.Phone).NotEmpty();
        RuleFor(x => x.Role).NotEmpty();
    }
}

public sealed class ImpersonateRequestValidator : AbstractValidator<ImpersonateRequestDto>
{
    public ImpersonateRequestValidator()
    {
        RuleFor(x => x.TargetUserId).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
        RuleFor(x => x.DurationMinutes).InclusiveBetween(5, 120);
    }
}

public sealed class CreateMenuItemRequestValidator : AbstractValidator<CreateMenuItemRequest>
{
    public CreateMenuItemRequestValidator()
    {
        RuleFor(x => x.CategoryId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Price).GreaterThanOrEqualTo(0);
    }
}

public sealed class AddOrderLineRequestValidator : AbstractValidator<AddOrderLineRequest>
{
    public AddOrderLineRequestValidator()
    {
        RuleFor(x => x.MenuItemId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0);
    }
}

public sealed class PayCashRequestValidator : AbstractValidator<PayCashRequest>
{
    public PayCashRequestValidator()
    {
        RuleFor(x => x.CustomerPhone).NotEmpty();
        RuleFor(x => x.ReceivedAmount).GreaterThan(0);
    }
}

public sealed class AdjustInventoryRequestValidator : AbstractValidator<AdjustInventoryRequest>
{
    public AdjustInventoryRequestValidator()
    {
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
        RuleFor(x => x.QuantityChange).NotEqual(0);
    }
}
