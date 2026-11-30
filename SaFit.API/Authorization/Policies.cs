namespace SaFit.API.Authorization;

// Имена policies — константами, чтобы [Authorize(Policy = ...)] не опечатывать.
public static class Policies
{
    public const string RequireAdminRole = "RequireAdminRole";
    public const string RequireModeratorOrAdmin = "RequireModeratorOrAdmin";
    public const string RequireEmailConfirmed = "RequireEmailConfirmed";
    public const string RequirePremiumSubscription = "RequirePremiumSubscription";
    public const string RequireMinimumAge = "RequireMinimumAge";
    public const string ResourceOwner = "ResourceOwner";

    // Permission-based: Can{Action}{Entity}, проверка через таблицы RolePermissions в базе.
    public const string CanViewAuditLog = "CanViewAuditLog";
    public const string CanManageUsers = "CanManageUsers";
    public const string CanManageRoles = "CanManageRoles";
    public const string CanViewStatistics = "CanViewStatistics";
    public const string CanModerateOutfits = "CanModerateOutfits";
}
