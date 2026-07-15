using System.Security.Claims;
using MposApi.Application.Abstractions;
using MposApi.Application.Abstractions.Persistence;
using MposApi.Contracts.Constants;
using MposApi.Infrastructure.Persistence;

namespace MposApi.Api.Middleware;

public sealed class TenantContextMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(
        HttpContext context,
        TenantContext tenantContext,
        CurrentUser currentUser,
        IOrganizationRepository organizationRepository,
        IBranchRepository branchRepository)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            PopulateCurrentUser(context, currentUser);

            Guid? organizationId = null;
            Guid? branchId = null;

            if (context.Request.Headers.TryGetValue(ApiHeaders.OrganizationId, out var orgHeader)
                && Guid.TryParse(orgHeader.FirstOrDefault(), out var parsedOrgId))
            {
                organizationId = parsedOrgId;
            }
            else if (Guid.TryParse(context.User.FindFirstValue("org_id"), out var claimOrgId))
            {
                organizationId = claimOrgId;
            }

            if (context.Request.Headers.TryGetValue(ApiHeaders.BranchId, out var branchHeader)
                && Guid.TryParse(branchHeader.FirstOrDefault(), out var parsedBranchId))
            {
                branchId = parsedBranchId;
            }
            else if (Guid.TryParse(context.User.FindFirstValue("branch_id"), out var claimBranchId))
            {
                branchId = claimBranchId;
            }

            if (organizationId.HasValue
                && !await organizationRepository.UserHasReadAccessAsync(currentUser.UserId, organizationId.Value, context.RequestAborted))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsJsonAsync(new { message = "Invalid organization context." });

                return;
            }

            if (branchId.HasValue
                && !await branchRepository.UserHasAccessAsync(currentUser.UserId, branchId.Value, context.RequestAborted))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsJsonAsync(new { message = "Invalid branch context." });

                return;
            }

            tenantContext.Set(organizationId, branchId);
        }

        await next(context);
    }

    private static void PopulateCurrentUser(HttpContext context, CurrentUser currentUser)
    {
        var userId = Guid.Parse(context.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? context.User.FindFirstValue("sub")
            ?? throw new InvalidOperationException("Missing user id claim."));

        var sessionId = context.User.FindFirstValue("session_id");
        var isPlatformAdmin = context.User.FindFirstValue("platform_admin") == "true";
        var isImpersonating = context.User.FindFirstValue("imp") == "true";
        Guid? impersonatorId = Guid.TryParse(context.User.FindFirstValue("act"), out var actorId) ? actorId : null;
        var roles = context.User.FindAll(ClaimTypes.Role).Select(x => x.Value).Distinct().ToList();
        var permissions = context.User.FindAll("permission").Select(x => x.Value).Distinct().ToList();

        currentUser.Set(userId, sessionId, isPlatformAdmin, isImpersonating, impersonatorId, roles, permissions);
    }
}
