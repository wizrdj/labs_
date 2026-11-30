using Microsoft.EntityFrameworkCore;
using SaFit.Application.Services;
using SaFit.Domain;
using SaFit.Infrastructure.Persistence;

namespace SaFit.API.BackgroundServices;

// Фоновый писатель журнала безопасности: читает события из AuditQueue и пишет в базу пачками.
// Это и есть «асинхронное сохранение, не блокировать основной поток» из Задания 9.
// Плюс background job очистки: раз в сутки удаляет записи старше RetentionDays.
public class AuditLogWriter : BackgroundService
{
    private const int RetentionDays = 90;
    private const int BatchSize = 50;

    private readonly AuditQueue _queue;
    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<AuditLogWriter> _logger;

    public AuditLogWriter(AuditQueue queue, IServiceScopeFactory scopes, ILogger<AuditLogWriter> logger)
    {
        _queue = queue;
        _scopes = scopes;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var cleanup = CleanupLoopAsync(stoppingToken);

        try
        {
            await WriteLoopAsync(stoppingToken);
        }
        catch (OperationCanceledException) { /* остановка приложения */ }

        await cleanup;
    }

    private async Task WriteLoopAsync(CancellationToken stoppingToken)
    {
        // DbContext — Scoped, а BackgroundService живёт как Singleton: на каждую пачку свой scope.
        while (await _queue.Reader.WaitToReadAsync(stoppingToken))
        {
            var batch = new List<SecurityAuditLog>(BatchSize);
            while (batch.Count < BatchSize && _queue.Reader.TryRead(out var entry))
                batch.Add(entry);

            if (batch.Count == 0) continue;

            try
            {
                using var scope = _scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                db.SecurityAuditLogs.AddRange(batch);
                await db.SaveChangesAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Не удалось записать {Count} событий аудита", batch.Count);
            }
        }
    }

    private async Task CleanupLoopAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(24));
        try
        {
            while (await timer.WaitForNextTickAsync(ct))
            {
                using var scope = _scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var threshold = DateTime.UtcNow.AddDays(-RetentionDays);
                var removed = await db.SecurityAuditLogs
                    .Where(l => l.Timestamp < threshold)
                    .ExecuteDeleteAsync(ct);   // один DELETE ... WHERE, без загрузки строк
                _logger.LogInformation("Аудит: удалено {Removed} записей старше {Days} дней", removed, RetentionDays);
            }
        }
        catch (OperationCanceledException) { }
    }
}
