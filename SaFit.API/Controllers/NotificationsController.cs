using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SaFit.API.Realtime;
using SaFit.Application.Interfaces;

namespace SaFit.API.Controllers;

[ApiController, Authorize, Route("api/notifications")]
public sealed class NotificationsController : ControllerBase
{
    private readonly IAppDbContext _db;
    private readonly INotificationService _notifications;
    public NotificationsController(IAppDbContext db, INotificationService notifications) { _db = db; _notifications = notifications; }
    private Guid UserId => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : Guid.Empty;

    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] bool? isRead = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 1, 100);
        var q = _db.Notifications.AsNoTracking().Where(n => n.UserId == UserId);
        if (isRead.HasValue) q = q.Where(n => n.IsRead == isRead.Value);
        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(n => n.CreatedAt).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return Ok(new { items, page, pageSize, total });
    }

    [HttpGet("unread-count")]
    public async Task<IActionResult> UnreadCount(CancellationToken ct)
        => Ok(new { count = await _db.Notifications.CountAsync(n => n.UserId == UserId && !n.IsRead, ct) });

    [HttpPut("{id:guid}/read")]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken ct)
    {
        var item = await _db.Notifications.FirstOrDefaultAsync(n => n.Id == id && n.UserId == UserId, ct);
        if (item is null) return NotFound();
        item.MarkAsRead(); await _db.SaveChangesAsync(ct);
        await _notifications.CreateAsync(UserId, Domain.NotificationType.Info, "Уведомления обновлены", "Уведомление отмечено прочитанным.", category: Domain.NotificationCategory.System, ct: ct);
        return NoContent();
    }

    [HttpPost("mark-all-read")]
    public async Task<IActionResult> MarkAllRead(CancellationToken ct)
    {
        var items = await _db.Notifications.Where(n => n.UserId == UserId && !n.IsRead).ToListAsync(ct);
        foreach (var item in items) item.MarkAsRead();
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var item = await _db.Notifications.FirstOrDefaultAsync(n => n.Id == id && n.UserId == UserId, ct);
        if (item is null) return NotFound();
        _db.Notifications.Remove(item); await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}