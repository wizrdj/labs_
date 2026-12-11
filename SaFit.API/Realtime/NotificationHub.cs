using System.Collections.Concurrent;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.SignalR;
using SaFit.Application.Interfaces;

namespace SaFit.API.Realtime;

[Authorize]
public sealed class NotificationHub : Hub<INotificationClient>
{
    private static readonly ConcurrentDictionary<Guid, ConcurrentDictionary<string, byte>> Connections = new();
    private readonly ILogger<NotificationHub> _logger;
    private readonly IAppDbContext _db;

    public NotificationHub(ILogger<NotificationHub> logger, IAppDbContext db) { _logger = logger; _db = db; }

    private Guid UserId => Guid.TryParse(Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id)
        ? id : throw new HubException("Invalid user identity.");

    public override async Task OnConnectedAsync()
    {
        var userId = UserId;
        var set = Connections.GetOrAdd(userId, _ => new ConcurrentDictionary<string, byte>());
        var wasOffline = set.IsEmpty;
        set[Context.ConnectionId] = 0;
        await Groups.AddToGroupAsync(Context.ConnectionId, $"user_{userId}");
        await Groups.AddToGroupAsync(Context.ConnectionId, $"wardrobe_{userId}");
        var unread = await _db.Notifications.CountAsync(n => n.UserId == userId && !n.IsRead);
        await Clients.Caller.UnreadCountUpdated(unread);
        if (wasOffline) await Clients.Others.UserOnline(userId);
        _logger.LogInformation("SignalR connected: user {UserId}, connection {ConnectionId}", userId, Context.ConnectionId);
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = UserId;
        if (Connections.TryGetValue(userId, out var set))
        {
            set.TryRemove(Context.ConnectionId, out _);
            if (set.IsEmpty)
            {
                Connections.TryRemove(userId, out _);
                await Clients.Others.UserOffline(userId);
            }
        }
        _logger.LogInformation(exception, "SignalR disconnected: user {UserId}", userId);
        await base.OnDisconnectedAsync(exception);
    }

    // Dynamic resource groups are restricted to the authenticated user's own resources.
    public async Task JoinGroup(string groupName)
    {
        if (string.IsNullOrWhiteSpace(groupName) || groupName.Length > 80) throw new HubException("Invalid group.");
        var prefix = $"user_{UserId}";
        if (groupName != prefix && groupName != $"wardrobe_{UserId}")
            throw new HubException("You cannot join this group.");
        await Groups.AddToGroupAsync(Context.ConnectionId, groupName);
        _logger.LogInformation("Connection {ConnectionId} joined {Group}", Context.ConnectionId, groupName);
    }

    public async Task LeaveGroup(string groupName)
    {
        if (groupName == $"user_{UserId}" || groupName == $"wardrobe_{UserId}")
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);
    }

    public Task<IReadOnlyList<Guid>> GetOnlineUsers()
        => Task.FromResult<IReadOnlyList<Guid>>(Connections.Keys.ToArray());
}
