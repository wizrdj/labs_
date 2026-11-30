namespace SaFit.Domain;

// Одна сессия = один refresh-токен = одно устройство. У пользователя их может быть несколько.
// Сам refresh-токен в базе не хранится — только SHA256-хеш: утечка базы не даёт войти.
public class UserSession : BaseEntity
{
    public Guid UserId { get; private set; }
    public User? User { get; private set; }

    public string RefreshTokenHash { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public string DeviceInfo { get; private set; }
    public string IpAddress { get; private set; }
    public bool IsRevoked { get; private set; }

    private UserSession() { RefreshTokenHash = ""; DeviceInfo = ""; IpAddress = ""; }

    public UserSession(Guid userId, string refreshTokenHash, DateTime expiresAt, string deviceInfo, string ipAddress)
    {
        UserId = userId;
        RefreshTokenHash = refreshTokenHash;
        ExpiresAt = expiresAt;
        DeviceInfo = deviceInfo;
        IpAddress = ipAddress;
        IsRevoked = false;
    }

    public bool IsActive => !IsRevoked && ExpiresAt > DateTime.UtcNow;

    public void Revoke()
    {
        IsRevoked = true;
        UpdatedAt = DateTime.UtcNow;
    }

    // Ротация: старый refresh становится недействительным, в этой же сессии появляется новый.
    public void Rotate(string newRefreshTokenHash, DateTime newExpiresAt)
    {
        RefreshTokenHash = newRefreshTokenHash;
        ExpiresAt = newExpiresAt;
        UpdatedAt = DateTime.UtcNow;
    }
}

// Дополнительные claims пользователя: SubscriptionLevel=Premium, Department=... и т.п.
// Попадают в access-токен при входе.
public class UserClaim : BaseEntity
{
    public Guid UserId { get; private set; }
    public User? User { get; private set; }
    public string ClaimType { get; private set; }
    public string ClaimValue { get; private set; }

    private UserClaim() { ClaimType = ""; ClaimValue = ""; }
    public UserClaim(Guid userId, string claimType, string claimValue)
    {
        UserId = userId;
        ClaimType = claimType;
        ClaimValue = claimValue;
    }
}
