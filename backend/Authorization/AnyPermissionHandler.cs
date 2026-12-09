using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using SeconSbtiBackend.Interfaces;

namespace SeconSbtiBackend.Authorization;

public class AnyPermissionHandler(IPermissionService permissionService) : AuthorizationHandler<HasAnyPermissionAttribute>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        HasAnyPermissionAttribute requirement)
    {
        var userIdClaim = context.User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!Guid.TryParse(userIdClaim, out var userId))
        {
            return;
        }

        foreach (var permission in requirement.Permissions)
        {
            if (await permissionService.HasPermissionAsync(userId, permission))
            {
                context.Succeed(requirement);
                return;
            }
        }
    }
}
