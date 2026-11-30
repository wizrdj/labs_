using Microsoft.Extensions.Options;
using SaFit.Application.Common;
using SaFit.Application.DTOs;
using SaFit.Application.Interfaces;
using SaFit.Domain;
using SaFit.Infrastructure.Auth;

namespace SaFit.Tests;

// Заглушки для тестов сервисов. Интерфейсы — чтобы в тесты не тащить HttpContext и фоновые очереди.

public class FakeCurrentUser : ICurrentUser, IRequestContext
{
    public FakeCurrentUser(Guid id, params string[] roles)
    {
        Id = id;
        Roles = roles;
        IsAuthenticated = true;
    }

    public static FakeCurrentUser Admin() => new(SqliteTestDb.AdminId, RoleNames.Admin);
    public static FakeCurrentUser Den() => new(SqliteTestDb.DenId, RoleNames.User);
    public static FakeCurrentUser Anonymous() => new(Guid.Empty) { IsAuthenticated = false };

    public bool IsAuthenticated { get; init; }
    public Guid Id { get; }
    public IReadOnlyCollection<string> Roles { get; }
    public bool IsInRole(string role) => Roles.Contains(role);

    public string IpAddress => "127.0.0.1";
    public string UserAgent => "xunit";
}

// Аудит в тестах: просто копим события в список, чтобы можно было проверить, что залогировалось.
public class RecordingAuditService : IAuditService
{
    public List<(SecurityEventType Type, bool Success, Guid? UserId)> Events { get; } = new();

    public ValueTask LogAsync(SecurityEventType type, bool success, Guid? userId = null, string? email = null, object? details = null)
    {
        Events.Add((type, success, userId));
        return ValueTask.CompletedTask;
    }

    public Task<PagedResult<AuditLogDto>> QueryAsync(AuditQueryParameters query) => throw new NotSupportedException();
    public Task<PagedResult<AuditLogDto>> QueryByUserAsync(Guid userId, AuditQueryParameters query) => throw new NotSupportedException();
    public Task<List<SuspiciousActivityDto>> GetSuspiciousAsync(int failedLoginThreshold = 3, int windowMinutes = 60) => throw new NotSupportedException();
}

public class RecordingEmailSender : IEmailSender
{
    public List<(string To, string Subject, string Body)> Sent { get; } = new();

    public Task SendAsync(string to, string subject, string body, CancellationToken ct = default)
    {
        Sent.Add((to, subject, body));
        return Task.CompletedTask;
    }
}

public static class TestJwt
{
    public static JwtOptions Options() => new()
    {
        Secret = "test-secret-key-for-unit-tests-0123456789abcdef",
        Issuer = "SaFit.Tests",
        Audience = "SaFit.Tests.Client",
        AccessTokenExpirationMinutes = 15,
        RefreshTokenExpirationDays = 7
    };

    public static JwtTokenService Service() => new(Microsoft.Extensions.Options.Options.Create(Options()));
}
