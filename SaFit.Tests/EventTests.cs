using FluentAssertions;
using SaFit.Application.DTOs;
using SaFit.Application.Validators;
using SaFit.Domain;

namespace SaFit.Tests;

public class EventTests
{
    // --- доменный бизнес-метод IsExpired() ---

    [Fact]
    public void IsExpired_pastDate_returns_true()
    {
        var ev = new Event(Guid.NewGuid(), "Старое", EventType.Other,
            new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc), null);

        ev.IsExpired().Should().BeTrue();
    }

    [Fact]
    public void IsExpired_futureDate_returns_false()
    {
        var ev = new Event(Guid.NewGuid(), "Будущее", EventType.Other,
            new DateTime(2099, 1, 1, 0, 0, 0, DateTimeKind.Utc), null);

        ev.IsExpired().Should().BeFalse();
    }

    // --- валидатор CreateEventDto ---

    private static CreateEventDto ValidDto() => new()
    {
        UserId = Guid.NewGuid(),
        Title = "Собеседование",
        Type = EventType.Interview,
        Date = DateTime.UtcNow.AddDays(7),
        DressCode = "smart casual"
    };

    [Fact]
    public void Validator_valid_future_event_passes()
    {
        var result = new CreateEventDtoValidator().Validate(ValidDto());
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validator_date_in_past_is_invalid()
    {
        var dto = ValidDto();
        dto.Date = DateTime.UtcNow.AddDays(-1); // вчера

        var result = new CreateEventDtoValidator().Validate(dto);
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void Validator_empty_title_is_invalid()
    {
        var dto = ValidDto();
        dto.Title = "";

        var result = new CreateEventDtoValidator().Validate(dto);
        result.IsValid.Should().BeFalse();
    }
}