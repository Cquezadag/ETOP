using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

namespace ETOP.Infrastructure.Authorization;

public class PermissionAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        var permissions = context.User.Claims
            .Where(c => c.Type == "permission")
            .Select(c => c.Value)
            .ToHashSet();

        if (permissions.Contains(requirement.Permission) ||
            permissions.Contains("platform:admin"))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
