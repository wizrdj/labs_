namespace SaFit.Domain;

// Право на действие. Роль — это набор прав; проверка «может ли пользователь X» идёт через
// User → UserRoles → Role → RolePermissions → Permission.
public class Permission : BaseEntity
{
    public string Name { get; private set; }         // CanModerateOutfits, CanManageUsers, ...
    public string Description { get; private set; }
    public string Category { get; private set; }     // группировка: Outfits, Users, Roles, Audit

    private Permission() { Name = ""; Description = ""; Category = ""; }
    public Permission(string name, string description, string category)
    {
        Name = name;
        Description = description;
        Category = category;
    }

    public ICollection<RolePermission> RolePermissions { get; private set; } = new List<RolePermission>();
}

// M2M роль ↔ право. Составной ключ (RoleId, PermissionId).
public class RolePermission
{
    public Guid RoleId { get; private set; }
    public Role? Role { get; private set; }

    public Guid PermissionId { get; private set; }
    public Permission? Permission { get; private set; }

    private RolePermission() { }
    public RolePermission(Guid roleId, Guid permissionId)
    {
        RoleId = roleId;
        PermissionId = permissionId;
    }
}

// Имена прав — константами, чтобы не опечататься в строках по всему проекту.
public static class Permissions
{
    public const string CanModerateOutfits = "CanModerateOutfits";
    public const string CanDeleteAnyOutfit = "CanDeleteAnyOutfit";
    public const string CanManageUsers = "CanManageUsers";
    public const string CanManageRoles = "CanManageRoles";
    public const string CanViewAuditLog = "CanViewAuditLog";
    public const string CanPublishOutfit = "CanPublishOutfit";
    public const string CanViewStatistics = "CanViewStatistics";
}

public static class RoleNames
{
    public const string Admin = "Admin";
    public const string Moderator = "Moderator";
    public const string User = "User";
    public const string Stylist = "Stylist";
}
