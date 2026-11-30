namespace SaFit.Domain;

public enum UserCategory
{
    Male,
    Female,
    Unisex,
    All
}

// Пользователь SaFit. С Лабы №4 — ещё и учётная запись: email, хеш пароля, флаги состояния.
// Пароль в открытом виде здесь не появляется никогда — только PasswordHash + PasswordSalt.
public class User : BaseEntity
{
    public string Email { get; private set; }
    public string Username { get; private set; }
    public string PasswordHash { get; private set; }
    public string PasswordSalt { get; private set; }
    public string FirstName { get; private set; }
    public string LastName { get; private set; }
    public DateTime? DateOfBirth { get; private set; }
    public string? PhoneNumber { get; private set; }
    public UserCategory Category { get; private set; }

    public DateTime? LastLoginAt { get; private set; }
    public bool IsEmailConfirmed { get; private set; }
    public bool IsActive { get; private set; } = true;
    public bool IsDeleted { get; private set; }

    // Токены подтверждения email и сброса пароля храним прямо в пользователе (хеш не нужен —
    // они одноразовые и короткоживущие). Null = токена нет.
    public string? EmailConfirmationToken { get; private set; }
    public string? PasswordResetToken { get; private set; }
    public DateTime? PasswordResetTokenExpiresAt { get; private set; }

    public ICollection<WardrobeItem> WardrobeItems { get; private set; } = new List<WardrobeItem>();
    public ICollection<Event> Events { get; private set; } = new List<Event>();
    public ICollection<Outfit> Outfits { get; private set; } = new List<Outfit>();
    public ICollection<UserRole> UserRoles { get; private set; } = new List<UserRole>();
    public ICollection<UserClaim> Claims { get; private set; } = new List<UserClaim>();
    public ICollection<UserSession> Sessions { get; private set; } = new List<UserSession>();
    public ICollection<Follow> Following { get; private set; } = new List<Follow>();  // кого Я читаю
    public ICollection<Follow> Followers { get; private set; } = new List<Follow>();  // кто читает МЕНЯ

    // Конструктор для EF Core (материализация из базы) — приватный, снаружи не нужен.
    private User() { Email = ""; Username = ""; PasswordHash = ""; PasswordSalt = ""; FirstName = ""; LastName = ""; }

    public User(string email, string username, string passwordHash, string passwordSalt,
        string firstName, string lastName, DateTime? dateOfBirth, string? phoneNumber, UserCategory category)
    {
        Email = email;
        Username = username;
        PasswordHash = passwordHash;
        PasswordSalt = passwordSalt;
        FirstName = firstName;
        LastName = lastName;
        DateOfBirth = dateOfBirth;
        PhoneNumber = phoneNumber;
        Category = category;
        IsActive = true;
        IsEmailConfirmed = false;
        IsDeleted = false;
    }

    public string FullName => $"{FirstName} {LastName}".Trim();

    // Username и Email при обновлении профиля не меняем — это идентификаторы.
    public void UpdateProfile(string firstName, string lastName, DateTime? dateOfBirth, string? phoneNumber, UserCategory category)
    {
        FirstName = firstName;
        LastName = lastName;
        DateOfBirth = dateOfBirth;
        PhoneNumber = phoneNumber;
        Category = category;
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetPassword(string passwordHash, string passwordSalt)
    {
        PasswordHash = passwordHash;
        PasswordSalt = passwordSalt;
        PasswordResetToken = null;
        PasswordResetTokenExpiresAt = null;
        UpdatedAt = DateTime.UtcNow;
    }

    public void RecordLogin() => LastLoginAt = DateTime.UtcNow;

    public void SetEmailConfirmationToken(string token) => EmailConfirmationToken = token;

    // Бизнес-правило: подтвердить email можно только правильным токеном.
    public bool ConfirmEmail(string token)
    {
        if (EmailConfirmationToken == null || EmailConfirmationToken != token) return false;
        IsEmailConfirmed = true;
        EmailConfirmationToken = null;
        UpdatedAt = DateTime.UtcNow;
        return true;
    }

    // Админ создаёт пользователя уже подтверждённым — письмо не нужно.
    public void ConfirmEmailByAdmin()
    {
        IsEmailConfirmed = true;
        EmailConfirmationToken = null;
    }

    public void SetPasswordResetToken(string token, TimeSpan lifetime)
    {
        PasswordResetToken = token;
        PasswordResetTokenExpiresAt = DateTime.UtcNow.Add(lifetime);
    }

    public bool IsPasswordResetTokenValid(string token) =>
        PasswordResetToken != null
        && PasswordResetToken == token
        && PasswordResetTokenExpiresAt.HasValue
        && PasswordResetTokenExpiresAt.Value > DateTime.UtcNow;

    public void Block() { IsActive = false; UpdatedAt = DateTime.UtcNow; }
    public void Unblock() { IsActive = true; UpdatedAt = DateTime.UtcNow; }

    // Soft delete: строка остаётся, но пользователь «не существует» для входа и выборок.
    public void SoftDelete() { IsDeleted = true; IsActive = false; UpdatedAt = DateTime.UtcNow; }

    // Может ли войти: активен, не удалён.
    public bool CanLogin() => IsActive && !IsDeleted;

    // Бизнес-метод: нельзя подписаться на самого себя.
    public bool CanFollow(Guid otherUserId) => otherUserId != Id;

    public int? Age
    {
        get
        {
            if (!DateOfBirth.HasValue) return null;
            var today = DateTime.UtcNow.Date;
            var age = today.Year - DateOfBirth.Value.Year;
            if (DateOfBirth.Value.Date > today.AddYears(-age)) age--;
            return age;
        }
    }
}
