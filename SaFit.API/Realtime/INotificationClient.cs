using SaFit.Domain;

namespace SaFit.API.Realtime;

public interface INotificationClient
{
    Task ReceiveNotification(Notification notification);
    Task NotificationRead(Guid notificationId);
    Task UnreadCountUpdated(int count);
    Task UserOnline(Guid userId);
    Task UserOffline(Guid userId);
    Task WardrobeChanged(object payload);
    Task OutfitChanged(object payload);
    Task EventChanged(object payload);
}