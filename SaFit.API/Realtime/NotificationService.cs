using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using SaFit.Application.Interfaces;
using SaFit.Domain;

namespace SaFit.API.Realtime;

public interface INotificationService
{
    Task<Notification> CreateAsync(Guid userId, NotificationType type, string title, string message,
        string? link = null, NotificationPriority priority = NotificationPriority.Normal,
        NotificationCategory category = NotificationCategory.System, CancellationToken ct = default);
    Task NotifyReadAsync(Guid userId, Guid notificationId, CancellationToken ct = default);
    Task NotifyUnreadCountAsync(Guid userId, CancellationToken ct = default);
    Task PublishWardrobeChanged(Guid userId, object payload, CancellationToken ct = default);
    Task PublishOutfitChanged(Guid userId, object payload, CancellationToken ct = default);
    Task PublishEventChanged(Guid userId, object payload, CancellationToken ct = default);
}

public sealed class NotificationService : INotificationService
{
    private readonly IAppDbContext _db;
    private readonly IHubContext<NotificationHub, INotificationClient> _hub;
    private readonly ILogger<NotificationService> _logger;
    public NotificationService(IAppDbContext db, IHubContext<NotificationHub, INotificationClient> hub, ILogger<NotificationService> logger)
    { _db = db; _hub = hub; _logger = logger; }

    public async Task<Notification> CreateAsync(Guid userId, NotificationType type, string title, string message,
        string? link = null, NotificationPriority priority = NotificationPriority.Normal,
        NotificationCategory category = NotificationCategory.System, CancellationToken ct = default)
    {
        var notification = new Notification(userId, type, title, message, link, priority, category);
        _db.Notifications.Add(notification);
        await _db.SaveChangesAsync(ct);
        await _hub.Clients.Group($"user_{userId}").ReceiveNotification(notification);
        await NotifyUnreadCountAsync(userId, ct);
        _logger.LogInformation("Notification {NotificationId} created for {UserId}", notification.Id, userId);
        return notification;
    }

    public async Task NotifyReadAsync(Guid userId, Guid notificationId, CancellationToken ct = default)
    {
        await _hub.Clients.Group($"user_{userId}").NotificationRead(notificationId);
        await NotifyUnreadCountAsync(userId, ct);
    }

    public async Task NotifyUnreadCountAsync(Guid userId, CancellationToken ct = default)
    {
        var unread = await _db.Notifications.CountAsync(n => n.UserId == userId && !n.IsRead, ct);
        await _hub.Clients.Group($"user_{userId}").UnreadCountUpdated(unread);
    }

    public Task PublishWardrobeChanged(Guid userId, object payload, CancellationToken ct = default)
        => _hub.Clients.Group($"wardrobe_{userId}").WardrobeChanged(payload);
    public Task PublishOutfitChanged(Guid userId, object payload, CancellationToken ct = default)
        => _hub.Clients.Group($"user_{userId}").OutfitChanged(payload);
    public Task PublishEventChanged(Guid userId, object payload, CancellationToken ct = default)
        => _hub.Clients.Group($"user_{userId}").EventChanged(payload);
}