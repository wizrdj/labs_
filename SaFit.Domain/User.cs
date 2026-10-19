namespace SaFit.Domain;

public enum UserCategory
{
    Male,
    Female,
    Unisex,
    All
}

public class User : BaseEntity
{
    
    public string Username { get; private set; }
    public string Name { get; private set; }
    public DateTime BirthDate { get; private set; }
    public UserCategory Category { get; private set; }
    public ICollection<WardrobeItem> WardrobeItems { get; private set; } = new List<WardrobeItem>();
    public ICollection<Event> Events { get; private set; } = new List<Event>();
    public ICollection<Outfit> Outfits { get; private set; } = new List<Outfit>();
    public ICollection<UserRole> UserRoles { get; private set; } = new List<UserRole>();
    public ICollection<Follow> Following { get; private set; } = new List<Follow>();  // кого Я читаю (я здесь Follower)
    public ICollection<Follow> Followers { get; private set; } = new List<Follow>();  // кто читает МЕНЯ (я здесь Following)





    public User(string username, string name, DateTime birthDate, UserCategory category)
    {
        Username = username;
        Name = name;
        BirthDate = birthDate;
        Category = category;
    }

    // Username (хэндл) не меняем при обновлении профиля.
    public void UpdateDetails(string name, DateTime birthDate, UserCategory category)
    {
        Name = name;
        BirthDate = birthDate;
        Category = category;
        UpdatedAt = DateTime.UtcNow;
    }

    // Бизнес-метод: нельзя подписаться на самого себя.
    public bool CanFollow(Guid otherUserId) => otherUserId != Id;
}
