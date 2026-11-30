using SaFit.Application.Common;
using SaFit.Application.DTOs;
using SaFit.Domain;

namespace SaFit.Application.Interfaces;

// Журнал безопасности. Log* кладёт событие в очередь и возвращается сразу —
// запись в базу делает фоновый сервис. Query* — чтение для админских эндпоинтов.
public interface IAuditService
{
    ValueTask LogAsync(SecurityEventType type, bool success, Guid? userId = null, string? email = null, object? details = null);

    Task<PagedResult<AuditLogDto>> QueryAsync(AuditQueryParameters query);
    Task<PagedResult<AuditLogDto>> QueryByUserAsync(Guid userId, AuditQueryParameters query);
    Task<List<SuspiciousActivityDto>> GetSuspiciousAsync(int failedLoginThreshold = 3, int windowMinutes = 60);
}

// Контекст запроса, который попадает в лог: откуда пришёл запрос.
public interface IRequestContext
{
    string IpAddress { get; }
    string UserAgent { get; }
}
