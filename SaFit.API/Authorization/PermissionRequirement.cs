using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using SaFit.Application.Interfaces;

namespace SaFit.API.Authorization;

// Custom requirement #2: у пользователя есть право (Permission) через одну из его ролей.
// Проверка идёт в базу: User → UserRoles → RolePermissions → Permission.Name.
// Права меняются без перевыпуска токена — в отличие от ролей, которые зашиты в JWT.
public class PermissionRequirement : IAuthorizationRequirement
{
    public string Permission { get; }
    public PermissionRequirement(string permission) => Permission = permission;
}

public class PermissionHandler : AuthorizationHandler<PermissionRequirement>
{
    private readonly IAppDbContext _db;

    public PermissionHandler(IAppDbContext db) => _db = db;

    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
    {
        var raw = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(raw, out var userId)) return;

        // EXISTS по цепочке join'ов — одна строка SQL, ни одной сущности в памяти.
        var has = await _db.UserRoles
            .AsNoTracking()
            .Where(ur => ur.UserId == userId)
            .SelectMany(ur => ur.Role!.RolePermissions)
            .AnyAsync(rp => rp.Permission!.Name == requirement.Permission);

        if (has) context.Succeed(requirement);
    }
}
