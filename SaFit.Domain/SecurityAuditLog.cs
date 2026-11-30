namespace SaFit.Domain;

public enum SecurityEventType
{
    Login,
    FailedLogin,
    Logout,
    TokenRefresh,
    Register,
    EmailConfirmed,
    PasswordResetRequested,
    PasswordReset,
    PasswordChanged,
    UserCreated,
    UserUpdated,
    UserDeleted,
    UserBlocked,
    UserUnblocked,
    RoleAssigned,
    RoleRevoked,
    SuspiciousActivity,
    AccessDenied
}

// Запись журнала безопасности. Пишется асинхронно (через очередь), чтобы не тормозить запрос.
public class SecurityAuditLog
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public SecurityEventType EventType { get; private set; }
    public Guid? UserId { get; private set; }
    public string? Email { get; private set; }       // если UserId неизвестен (неудачный вход)
    public string IpAddress { get; private set; }
    public string UserAgent { get; private set; }
    public bool Success { get; private set; }
    public string? Details { get; private set; }     // JSON с подробностями
    public DateTime Timestamp { get; private set; } = DateTime.UtcNow;

    private SecurityAuditLog() { IpAddress = ""; UserAgent = ""; }

    public SecurityAuditLog(SecurityEventType eventType, Guid? userId, string? email,
        string ipAddress, string userAgent, bool success, string? details)
    {
        EventType = eventType;
        UserId = userId;
        Email = email;
        IpAddress = ipAddress;
        UserAgent = userAgent;
        Success = success;
        Details = details;
    }
}
