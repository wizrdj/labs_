using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using SaFit.Application.Common;
using SaFit.Domain;

namespace SaFit.API.Authorization;

// Custom requirement #3 (resource-based): редактировать ресурс может его владелец,
// админ или модератор. Ресурс — любой объект с UserId (IOwnedResource).
// Используется не атрибутом, а вызовом IAuthorizationService.AuthorizeAsync(User, resource, policy).
public class ResourceOwnerRequirement : IAuthorizationRequirement { }

public class ResourceOwnerHandler : AuthorizationHandler<ResourceOwnerRequirement, IOwnedResource>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context,
        ResourceOwnerRequirement requirement, IOwnedResource resource)
    {
        if (context.User.IsInRole(RoleNames.Admin) || context.User.IsInRole(RoleNames.Moderator))
        {
            context.Succeed(requirement);
            return Task.CompletedTask;
        }

        var raw = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (Guid.TryParse(raw, out var userId) && userId == resource.UserId)
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}
