using FluentAssertions;

namespace SaFit.Tests;

public class SqliteProbeTests
{
    [Fact]
    public void Model_builds_on_sqlite_and_seed_is_present()
    {
        using var db = new SqliteTestDb();
        // если модель не строится на SQLite (uuid[] и т.п.) — упадёт тут
        db.Context.Roles.Count().Should().BeGreaterThan(0); // seed-роли на месте
    }
}