using System.Text.Json;
using System.Threading.Channels;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using SaFit.Application.Common;
using SaFit.Application.DTOs;
using SaFit.Application.Interfaces;
using SaFit.Domain;

namespace SaFit.Application.Services;

// Очередь событий безопасности. Singleton: один канал на приложение.
// Запрос кладёт событие и идёт дальше; фоновый сервис (API/BackgroundServices/AuditLogWriter)
// забирает из очереди и пишет в базу пачками. Так запись в лог не тормозит login.
public sealed class AuditQueue
{
    private readonly Channel<SecurityAuditLog> _channel = Channel.CreateBounded<SecurityAuditLog>(
        new BoundedChannelOptions(10_000) { FullMode = BoundedChannelFullMode.DropOldest });

    public ChannelWriter<SecurityAuditLog> Writer => _channel.Writer;
    public ChannelReader<SecurityAuditLog> Reader => _channel.Reader;
}

public class AuditService : IAuditService
{
    private readonly AuditQueue _queue;
    private readonly IRequestContext _request;
    private readonly IAppDbContext _db;
    private readonly IMapper _mapper;

    public AuditService(AuditQueue queue, IRequestContext request, IAppDbContext db, IMapper mapper)
    {
        _queue = queue;
        _request = request;
        _db = db;
        _mapper = mapper;
    }

    public ValueTask LogAsync(SecurityEventType type, bool success, Guid? userId = null, string? email = null, object? details = null)
    {
        var entry = new SecurityAuditLog(
            type, userId, email,
            _request.IpAddress, _request.UserAgent,
            success,
            details == null ? null : JsonSerializer.Serialize(details));

        return _queue.Writer.WriteAsync(entry);
    }

    public async Task<PagedResult<AuditLogDto>> QueryAsync(AuditQueryParameters query)
    {
        var q = Filter(_db.SecurityAuditLogs.AsNoTracking(), query);
        return await PageAsync(q, query);
    }

    public async Task<PagedResult<AuditLogDto>> QueryByUserAsync(Guid userId, AuditQueryParameters query)
    {
        var q = Filter(_db.SecurityAuditLogs.AsNoTracking().Where(l => l.UserId == userId), query);
        return await PageAsync(q, query);
    }

    // Подозрительная активность: ≥ threshold неудачных входов с одного IP или на один email за окно.
    // GroupBy + Count + Max — агрегация на стороне базы.
    public async Task<List<SuspiciousActivityDto>> GetSuspiciousAsync(int failedLoginThreshold = 3, int windowMinutes = 60)
    {
        var since = DateTime.UtcNow.AddMinutes(-windowMinutes);
        var failed = _db.SecurityAuditLogs.AsNoTracking()
            .Where(l => l.EventType == SecurityEventType.FailedLogin && l.Timestamp >= since);

        var byIp = await failed
            .GroupBy(l => l.IpAddress)
            .Where(g => g.Count() >= failedLoginThreshold)
            .Select(g => new SuspiciousActivityDto { Key = g.Key, Kind = "ip", FailedAttempts = g.Count(), LastAttemptAt = g.Max(x => x.Timestamp) })
            .ToListAsync();

        var byEmail = await failed
            .Where(l => l.Email != null)
            .GroupBy(l => l.Email!)
            .Where(g => g.Count() >= failedLoginThreshold)
            .Select(g => new SuspiciousActivityDto { Key = g.Key, Kind = "email", FailedAttempts = g.Count(), LastAttemptAt = g.Max(x => x.Timestamp) })
            .ToListAsync();

        // Плюс явно помеченные события (повторное использование отозванного refresh и т.п.)
        var flagged = await _db.SecurityAuditLogs.AsNoTracking()
            .Where(l => l.EventType == SecurityEventType.SuspiciousActivity && l.Timestamp >= since)
            .GroupBy(l => l.IpAddress)
            .Select(g => new SuspiciousActivityDto { Key = g.Key, Kind = "flagged", FailedAttempts = g.Count(), LastAttemptAt = g.Max(x => x.Timestamp) })
            .ToListAsync();

        return byIp.Concat(byEmail).Concat(flagged).OrderByDescending(x => x.LastAttemptAt).ToList();
    }

    private static IQueryable<SecurityAuditLog> Filter(IQueryable<SecurityAuditLog> q, AuditQueryParameters query)
    {
        if (query.EventType.HasValue) q = q.Where(l => l.EventType == query.EventType.Value);
        if (query.Success.HasValue) q = q.Where(l => l.Success == query.Success.Value);
        if (query.From.HasValue) q = q.Where(l => l.Timestamp >= query.From.Value);
        if (query.To.HasValue) q = q.Where(l => l.Timestamp <= query.To.Value);

        var asc = string.Equals(query.SortOrder, "asc", StringComparison.OrdinalIgnoreCase);
        return asc ? q.OrderBy(l => l.Timestamp) : q.OrderByDescending(l => l.Timestamp);
    }

    private async Task<PagedResult<AuditLogDto>> PageAsync(IQueryable<SecurityAuditLog> q, AuditQueryParameters query)
    {
        var total = await q.CountAsync();
        var items = await q.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToListAsync();
        return new PagedResult<AuditLogDto>
        {
            Items = _mapper.Map<IEnumerable<AuditLogDto>>(items),
            PageNumber = query.Page,
            PageSize = query.PageSize,
            TotalCount = total
        };
    }
}
