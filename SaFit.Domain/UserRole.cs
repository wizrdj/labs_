namespace SaFit.Domain;

public class Role : BaseEntity
{
    public string Name { get; private set; }
    public Role(string name) { Name = name; }
      
    public ICollection<UserRole> UserRoles { get; private set; } = new List<UserRole>();
}

  

public class UserRole
{
    public Guid UserId { get; private set; }
    public User? User { get; private set; }

    public Guid RoleId { get; private set; }
    public Role? Role { get; private set; }
    
  

    public UserRole(Guid userId, Guid roleId)
    {
        UserId = userId;
        RoleId = roleId;
    }

}