using FluentAssertions;
using SaFit.Domain;
using SaFit.Infrastructure;

namespace SaFit.Tests;

public class EventRepositoryTests
{
    private static string TempFile() =>
        Path.Combine(Path.GetTempPath(), $"***REMOVED***-event-{Guid.NewGuid()}.json");

    private static Event NewEvent(Guid? userId = null, string title = "Собеседование") =>
        new Event(userId ?? Guid.NewGuid(), title, EventType.Interview,
            new DateTime(2027, 1, 1, 10, 0, 0, DateTimeKind.Utc), "smart casual");

    [Fact]
    public async Task Create_then_GetById_returns_same_event()
    {
        var path = TempFile();
        var repo = new EventRepository(path);
        var created = await repo.CreateAsync(NewEvent());

        var fetched = await repo.GetByIdAsync(created.Id);

        fetched.Should().NotBeNull();
        fetched!.Id.Should().Be(created.Id);
        fetched.Title.Should().Be("Собеседование");
        File.Delete(path);
    }

    [Fact]
    public async Task GetById_missing_returns_null()
    {
        var path = TempFile();
        var repo = new EventRepository(path);

        (await repo.GetByIdAsync(Guid.NewGuid())).Should().BeNull();
        File.Delete(path);
    }

    [Fact]
    public async Task Update_changes_fields_and_keeps_id()
    {
        var path = TempFile();
        var repo = new EventRepository(path);
        var created = await repo.CreateAsync(NewEvent());

        created.UpdateDetails("Вечеринка", EventType.Party,
            new DateTime(2027, 6, 1, 20, 0, 0, DateTimeKind.Utc), null);
        await repo.UpdateAsync(created);
        var fetched = await repo.GetByIdAsync(created.Id);

        fetched!.Title.Should().Be("Вечеринка");
        fetched.Type.Should().Be(EventType.Party);
        File.Delete(path);
    }

    [Fact]
    public async Task Delete_removes_event()
    {
        var path = TempFile();
        var repo = new EventRepository(path);
        var created = await repo.CreateAsync(NewEvent());

        await repo.DeleteAsync(created.Id);

        (await repo.GetByIdAsync(created.Id)).Should().BeNull();
        File.Delete(path);
    }

    [Fact]
    public async Task FindByUser_returns_only_that_users_events()
    {
        var path = TempFile();
        var repo = new EventRepository(path);
        var user = Guid.NewGuid();
        await repo.CreateAsync(NewEvent(userId: user));
        await repo.CreateAsync(NewEvent(userId: Guid.NewGuid()));

        var found = await repo.FindByUserAsync(user);

        found.Should().ContainSingle();
        found.Should().OnlyContain(x => x.UserId == user);
        File.Delete(path);
    }
}