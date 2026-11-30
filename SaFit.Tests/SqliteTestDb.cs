using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SaFit.Infrastructure.Persistence;

namespace SaFit.Tests;

// Реальный AppDbContext поверх SQLite in-memory: ближе к Postgres, чем InMemory-провайдер
// (есть FK, уникальные индексы, настоящие транзакции). Соединение держим открытым на время теста —
// иначе ":memory:" база исчезнет вместе с закрытием соединения.
public sealed class SqliteTestDb : IDisposable
{
    // seed из конфигураций: admin (Admin123!) и den (User123!)
    public static readonly Guid AdminId = new("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    public static readonly Guid DenId = new("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    public static readonly Guid AdminRoleId = new("11111111-1111-1111-1111-111111111111");
    public static readonly Guid UserRoleId = new("22222222-2222-2222-2222-222222222222");

    private readonly SqliteConnection _connection;
    public AppDbContext Context { get; }

    public SqliteTestDb()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        Context = new AppDbContext(options);
        Context.Database.EnsureCreated(); // схема из модели + seed (HasData)
    }

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }
}
