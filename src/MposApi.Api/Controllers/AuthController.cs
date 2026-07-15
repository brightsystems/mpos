using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MposApi.Api.Extensions;
using MposApi.Application.Abstractions;
using MposApi.Contracts.Auth;
using MposApi.Contracts.Constants;

namespace MposApi.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController(IAuthService authService) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("otp/request")]
    public async Task<IResult> RequestOtp(
        [FromBody] OtpRequestDto request,
        [FromServices] IValidator<OtpRequestDto> validator,
        CancellationToken cancellationToken)
    {
        var validationResult = await validator.ValidateRequestAsync(request, cancellationToken);

        if (validationResult is not null)
        {
            return validationResult;
        }

        return (await authService.RequestOtpAsync(request, cancellationToken)).ToHttpResult();
    }

    [AllowAnonymous]
    [HttpPost("otp/verify")]
    public async Task<IResult> VerifyOtp(
        [FromBody] OtpVerifyRequestDto request,
        [FromServices] IValidator<OtpVerifyRequestDto> validator,
        CancellationToken cancellationToken)
    {
        var validationResult = await validator.ValidateRequestAsync(request, cancellationToken);

        if (validationResult is not null)
        {
            return validationResult;
        }

        return (await authService.VerifyOtpAsync(request, cancellationToken)).ToHttpResult();
    }

    [AllowAnonymous]
    [HttpPost("shift/login")]
    public async Task<IResult> ShiftLogin(
        [FromBody] ShiftLoginRequestDto request,
        CancellationToken cancellationToken) =>
        (await authService.ShiftLoginAsync(request, cancellationToken)).ToHttpResult();

    [AllowAnonymous]
    [HttpPost("refresh")]
    public async Task<IResult> Refresh(
        [FromBody] RefreshTokenRequestDto request,
        CancellationToken cancellationToken) =>
        (await authService.RefreshTokenAsync(request, cancellationToken)).ToHttpResult();

    [Authorize]
    [HttpGet("sessions")]
    public async Task<IResult> GetSessions(
        [FromServices] ICurrentUser currentUser,
        CancellationToken cancellationToken) =>
        (await authService.GetSessionsAsync(currentUser.UserId, currentUser.SessionId, cancellationToken)).ToHttpResult();

    [Authorize]
    [HttpPost("sessions/{sessionId:guid}/revoke")]
    public async Task<IResult> RevokeSession(
        Guid sessionId,
        [FromServices] ICurrentUser currentUser,
        CancellationToken cancellationToken) =>
        (await authService.RevokeSessionAsync(currentUser.UserId, sessionId, cancellationToken)).ToHttpResult();

    [Authorize]
    [HttpPost("sessions/revoke-all")]
    public async Task<IResult> RevokeAllSessions(
        [FromServices] ICurrentUser currentUser,
        CancellationToken cancellationToken) =>
        (await authService.RevokeAllSessionsAsync(currentUser.UserId, cancellationToken)).ToHttpResult();

    [Authorize(Policy = AuthPolicies.PlatformAdmin)]
    [HttpPost("impersonate")]
    public async Task<IResult> Impersonate(
        [FromBody] ImpersonateRequestDto request,
        [FromServices] ICurrentUser currentUser,
        [FromServices] IValidator<ImpersonateRequestDto> validator,
        CancellationToken cancellationToken)
    {
        var validationResult = await validator.ValidateRequestAsync(request, cancellationToken);

        if (validationResult is not null)
        {
            return validationResult;
        }

        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();

        return (await authService.ImpersonateAsync(currentUser.UserId, request, ipAddress, cancellationToken)).ToHttpResult();
    }
}
