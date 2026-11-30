namespace SaFit.Domain;

public class Role : BaseEntity
{
    public string Name { get; private set; }
    public string Description { get; private set; }

    private Role() { Name = ""; Description = ""; }
    public Role(string name, string description) { Name = name; Description = description; }

    public ICollection<UserRole> UserRoles { get; private set; } = new List<UserRole>();
    public ICollection<RolePermission> RolePermissions { get; private set; } = new List<RolePermission>();
}

// M2M пользователь ↔ роль с полезной нагрузкой: когда и кем назначена.
public class UserRole
{
    public Guid UserId { get; private set; }
    public User? User { get; private set; }

    public Guid RoleId { get; private set; }
    public Role? Role { get; private set; }

    public DateTime AssignedAt { get; private set; }
    public Guid? AssignedBy { get; private set; }   // null = назначено системой (регистрация, seed)

    private UserRole() { }

    public UserRole(Guid userId, Guid roleId, Guid? assignedBy = null)
    {
        UserId = userId;
        RoleId = roleId;
        AssignedAt = DateTime.UtcNow;
        AssignedBy = assignedBy;
    }
}
