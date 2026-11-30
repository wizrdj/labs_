using AutoMapper;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using SaFit.Application.DTOs;
using SaFit.Application.Mapping;
using SaFit.Application.Services;
using SaFit.Domain;

namespace SaFit.Tests;

public class AuditServiceTests
{
    private static IMapper Mapper() =>
        new MapperConfiguration(cfg => cfg.AddMaps(typeof(UserProfile).Assembly), new LoggerFactory()).CreateMapper();

    [Fact]
    public async Task LogAsync_puts_event_into_queue_without_touching_database()
    {
        using var db = new SqliteTestDb();
        var queue = new AuditQueue();
        var svc = new AuditService(queue, FakeCurrentUser.Den(), db.Context, Mapper());

        await svc.LogAsync(SecurityEventType.Login, true, SqliteTestDb.DenId, "den@***REMOVED***.app", new { device = "iphone" });

        db.Context.SecurityAuditLogs.Count().Should().Be(0);          // в базу — не сразу
        queue.Reader.TryRead(out var entry).Should().BeTrue();        // а в очередь — сразу
        entry!.EventType.Should().Be(SecurityEventType.Login);
        entry.IpAddress.Should().Be("127.0.0.1");
        entry.Details.Should().Contain("iphone");
    }

    [Fact]
    public async Task Suspicious_groups_failed_logins_by_ip()
    {
        using var db = new SqliteTestDb();
        for (var i = 0; i < 4; i++)
            db.Context.SecurityAuditLogs.Add(new SecurityAuditLog(SecurityEventType.FailedLogin, null, "x@y.z", "10.0.0.1", "ua", false, null));
        db.Context.SecurityAuditLogs.Add(new SecurityAuditLog(SecurityEventType.FailedLogin, null, "a@b.c", "10.0.0.2", "ua", false, null));
        await db.Context.SaveChangesAsync();

        var svc = new AuditService(new AuditQueue(), FakeCurrentUser.Admin(), db.Context, Mapper());
        var result = await svc.GetSuspiciousAsync(failedLoginThreshold: 3, windowMinutes: 60);

        result.Should().Contain(r => r.Kind == "ip" && r.Key == "10.0.0.1" && r.FailedAttempts == 4);
        result.Should().Contain(r => r.Kind == "email" && r.Key == "x@y.z");
        result.Should().NotContain(r => r.Key == "10.0.0.2");
    }

    [Fact]
    public async Task Query_filters_by_type_and_pages()
    {
        using var db = new SqliteTestDb();
        db.Context.SecurityAuditLogs.AddRange(
            new SecurityAuditLog(SecurityEventType.Login, SqliteTestDb.DenId, null, "ip", "ua", true, null),
            new SecurityAuditLog(SecurityEventType.Logout, SqliteTestDb.DenId, null, "ip", "ua", true, null),
            new SecurityAuditLog(SecurityEventType.Login, SqliteTestDb.AdminId, null, "ip", "ua", true, null));
        await db.Context.SaveChangesAsync();

        var svc = new AuditService(new AuditQueue(), FakeCurrentUser.Admin(), db.Context, Mapper());

        (await svc.QueryAsync(new AuditQueryParameters { EventType = SecurityEventType.Login })).TotalCount.Should().Be(2);
        (await svc.QueryByUserAsync(SqliteTestDb.DenId, new AuditQueryParameters())).TotalCount.Should().Be(2);
    }
}
