namespace SaFit.Domain;

public enum NotificationType { Info, Success, Warning, Error, Outfit, Event, Wardrobe }
public enum NotificationPriority { Low, Normal, High, Urgent }
public enum NotificationCategory { System, User, Security, Social, Wardrobe }

public sealed class Notification : BaseEntity
{
    public Guid UserId { get; private set; }
    public User? User { get; private set; }
    public NotificationType Type { get; private set; }
    public NotificationPriority Priority { get; private set; }
    public NotificationCategory Category { get; private set; }
    public string Title { get; private set; } = "";
    public string Message { get; private set; } = "";
    public string? Link { get; private set; }
    public bool IsRead { get; private set; }
    public DateTime? ReadAt { get; private set; }

    private Notification() { }
    public Notification(Guid userId, NotificationType type, string title, string message,
        string? link = null, NotificationPriority priority = NotificationPriority.Normal,
        NotificationCategory category = NotificationCategory.System)
    {
        if (userId == Guid.Empty) throw new ArgumentException("UserId is required.", nameof(userId));
        if (string.IsNullOrWhiteSpace(title) || title.Length > 160) throw new ArgumentException("Invalid title.", nameof(title));
        if (string.IsNullOrWhiteSpace(message) || message.Length > 2000) throw new ArgumentException("Invalid message.", nameof(message));
        UserId = userId; Type = type; Title = title; Message = message; Link = link;
        Priority = priority; Category = category;
    }
    public void MarkAsRead()
    {
        if (IsRead) return;
        IsRead = true; ReadAt = DateTime.UtcNow; UpdatedAt = DateTime.UtcNow;
    }
}