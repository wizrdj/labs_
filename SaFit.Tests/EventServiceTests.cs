using AutoMapper;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using SaFit.Application.Common;
using SaFit.Application.DTOs;
using SaFit.Application.Interfaces;
using SaFit.Application.Mapping;
using SaFit.Application.Services;
using SaFit.Application.Validators;
using SaFit.Domain;

namespace SaFit.Tests;

public class EventServiceTests
{
    private static readonly Guid AdminId = SqliteTestDb.AdminId;
    private static readonly Guid DenId = SqliteTestDb.DenId;

    private static IMapper Mapper() =>
        new MapperConfiguration(cfg => cfg.AddMaps(typeof(EventProfile).Assembly), new LoggerFactory())
            .CreateMapper();

    private static EventService Sut(SqliteTestDb db, ICurrentUser? user = null) =>
        new(db.Context, Mapper(), new CreateEventDtoValidator(), new UpdateEventDtoValidator(), user ?? FakeCurrentUser.Admin());

    private static CreateEventDto ValidCreateDto() => new()
    {
        Title = "Собеседование",
        Type = EventType.Interview,
        Date = DateTime.UtcNow.AddDays(7),
        DressCode = "smart casual"
    };

    private static Event Evt(string title, DateTime date, Guid? owner = null) =>
        new(owner ?? AdminId, title, EventType.Other, date, null);

    [Fact]
    public async Task CreateAsync_valid_persists_with_current_user_as_owner()
    {
        using var db = new SqliteTestDb();
        var result = await Sut(db, FakeCurrentUser.Den()).CreateAsync(ValidCreateDto());

        result.Title.Should().Be("Собеседование");
        result.UserId.Should().Be(DenId);
        (await db.Context.Events.FindAsync(result.Id)).Should().NotBeNull();
    }

    [Fact]
    public async Task CreateAsync_pastDate_throws_and_does_not_save()
    {
        using var db = new SqliteTestDb();
        var dto = ValidCreateDto();
        dto.Date = DateTime.UtcNow.AddDays(-1);

        var act = async () => await Sut(db).CreateAsync(dto);

        await act.Should().ThrowAsync<FluentValidation.ValidationException>();
        db.Context.Events.Count().Should().Be(0);
    }

    [Fact]
    public async Task GetByIdAsync_missing_returns_null()
    {
        using var db = new SqliteTestDb();
        (await Sut(db).GetByIdAsync(Guid.NewGuid())).Should().BeNull();
    }

    [Fact]
    public async Task UpdateAsync_foreign_event_is_forbidden()
    {
        using var db = new SqliteTestDb();
        var adminsEvent = Evt("Чужое", DateTime.UtcNow.AddDays(3), AdminId);
        db.Context.Events.Add(adminsEvent);
        await db.Context.SaveChangesAsync();

        var dto = new UpdateEventDto { Title = "X", Type = EventType.Other, Date = DateTime.UtcNow.AddDays(1) };
        var act = async () => await Sut(db, FakeCurrentUser.Den()).UpdateAsync(adminsEvent.Id, dto);

        await act.Should().ThrowAsync<ForbiddenAccessException>();
    }

    [Fact]
    public async Task UpdateAsync_missing_throws()
    {
        using var db = new SqliteTestDb();
        var dto = new UpdateEventDto { Title = "X", Type = EventType.Other, Date = DateTime.UtcNow.AddDays(1), DressCode = null };
        var act = async () => await Sut(db).UpdateAsync(Guid.NewGuid(), dto);

        await act.Should().ThrowAsync<KeyNotFoundException>();
    }

    [Fact]
    public async Task GetPagedAsync_filters_by_date_range()
    {
        using var db = new SqliteTestDb();
        db.Context.Events.AddRange(
            Evt("Прошлое",   new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc)),
            Evt("Будущее-1", new DateTime(2027, 6, 1, 0, 0, 0, DateTimeKind.Utc)),
            Evt("Будущее-2", new DateTime(2028, 6, 1, 0, 0, 0, DateTimeKind.Utc)));
        await db.Context.SaveChangesAsync();

        var page = await Sut(db).GetPagedAsync(new EventQueryParameters
        {
            DateFrom = new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        });

        page.TotalCount.Should().Be(2);
    }

    [Fact]
    public async Task GetUpcomingAsync_returns_only_future_and_only_own_for_regular_user()
    {
        using var db = new SqliteTestDb();
        db.Context.Events.AddRange(
            Evt("Прошлое", DateTime.UtcNow.AddDays(-5), DenId),
            Evt("Будущее", DateTime.UtcNow.AddDays(5), DenId),
            Evt("Чужое будущее", DateTime.UtcNow.AddDays(5), AdminId));
        await db.Context.SaveChangesAsync();

        (await Sut(db, FakeCurrentUser.Den()).GetUpcomingAsync()).Should().ContainSingle();
        (await Sut(db, FakeCurrentUser.Admin()).GetUpcomingAsync()).Should().HaveCount(2);
    }
}
