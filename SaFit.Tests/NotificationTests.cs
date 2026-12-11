using FluentAssertions;
using SaFit.Domain;

namespace SaFit.Tests;

public class NotificationTests
{
    [Fact]
    public void Constructor_sets_owner_and_defaults_unread()
    {
        var userId = Guid.NewGuid();
        var notification = new Notification(userId, NotificationType.Info, "Title", "Message");

        notification.UserId.Should().Be(userId);
        notification.IsRead.Should().BeFalse();
        notification.ReadAt.Should().BeNull();
        notification.Priority.Should().Be(NotificationPriority.Normal);
    }

    [Fact]
    public void MarkAsRead_sets_timestamp_and_is_idempotent()
    {
        var notification = new Notification(Guid.NewGuid(), NotificationType.Success, "Title", "Message");
        notification.MarkAsRead();
        var firstReadAt = notification.ReadAt;
        notification.MarkAsRead();

        notification.IsRead.Should().BeTrue();
        notification.ReadAt.Should().Be(firstReadAt);
        notification.ReadAt.Should().NotBeNull();
    }

    [Theory]
    [InlineData("", "Message")]
    [InlineData("Title", "")]
    public void Constructor_rejects_empty_content(string title, string message)
    {
        var act = () => new Notification(Guid.NewGuid(), NotificationType.Info, title, message);
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Constructor_rejects_empty_user()
    {
        var act = () => new Notification(Guid.Empty, NotificationType.Info, "Title", "Message");
        act.Should().Throw<ArgumentException>();
    }
}
