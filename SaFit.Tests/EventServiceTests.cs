using AutoMapper;
using FluentAssertions;
using Moq;
using SaFit.Application.DTOs;
using SaFit.Application.Services;
using SaFit.Application.Validators;
using SaFit.Domain;

namespace SaFit.Tests;

public class EventServiceTests
{
    private readonly Mock<IEventRepository> _repo = new();
    private readonly Mock<IMapper> _mapper = new();

    private EventService CreateSut() =>
        new EventService(
            _repo.Object,
            _mapper.Object,
            new CreateEventDtoValidator(),
            new UpdateEventDtoValidator());

    private static CreateEventDto ValidCreateDto() => new()
    {
        UserId = Guid.NewGuid(),
        Title = "Собеседование",
        Type = EventType.Interview,
        Date = DateTime.UtcNow.AddDays(7),
        DressCode = "smart casual"
    };

    [Fact]
    public async Task CreateAsync_valid_maps_saves_and_returns_dto()
    {
        var dto = ValidCreateDto();
        var entity = new Event(dto.UserId, dto.Title, dto.Type, dto.Date, dto.DressCode);
        var response = new EventResponseDto { Id = entity.Id, Title = dto.Title };

        _mapper.Setup(m => m.Map<Event>(dto)).Returns(entity);
        _repo.Setup(r => r.CreateAsync(entity)).ReturnsAsync(entity);
        _mapper.Setup(m => m.Map<EventResponseDto>(entity)).Returns(response);

        var result = await CreateSut().CreateAsync(dto);

        result.Should().BeSameAs(response);
        _repo.Verify(r => r.CreateAsync(entity), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_pastDate_throws_and_does_not_save()
    {
        var dto = ValidCreateDto();
        dto.Date = DateTime.UtcNow.AddDays(-1); // прошлое -> валидатор упадёт

        var act = async () => await CreateSut().CreateAsync(dto);

        await act.Should().ThrowAsync<FluentValidation.ValidationException>();
        _repo.Verify(r => r.CreateAsync(It.IsAny<Event>()), Times.Never);
    }

    [Fact]
    public async Task GetByIdAsync_missing_returns_null()
    {
        _repo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Event?)null);

        var result = await CreateSut().GetByIdAsync(Guid.NewGuid());

        result.Should().BeNull();
    }

    [Fact]
    public async Task UpdateAsync_missing_throws()
    {
        _repo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Event?)null);
        var dto = new UpdateEventDto
        {
            Title = "X", Type = EventType.Other, Date = DateTime.UtcNow.AddDays(1), DressCode = null
        };

        var act = async () => await CreateSut().UpdateAsync(Guid.NewGuid(), dto);

        await act.Should().ThrowAsync<KeyNotFoundException>();
    }

    [Fact]
    public async Task GetPagedAsync_filters_by_date_range()
    {
        var all = new List<Event>
        {
            new(Guid.NewGuid(), "Прошлое",  EventType.Other, new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc), null),
            new(Guid.NewGuid(), "Будущее-1", EventType.Other, new DateTime(2027, 6, 1, 0, 0, 0, DateTimeKind.Utc), null),
            new(Guid.NewGuid(), "Будущее-2", EventType.Other, new DateTime(2028, 6, 1, 0, 0, 0, DateTimeKind.Utc), null),
        };
        _repo.Setup(r => r.GetAllAsync()).ReturnsAsync(all);
        _mapper.Setup(m => m.Map<IEnumerable<EventListDto>>(It.IsAny<IEnumerable<Event>>()))
               .Returns((IEnumerable<Event> src) => src.Select(x => new EventListDto { Id = x.Id }).ToList());

        var page = await CreateSut().GetPagedAsync(new EventQueryParameters
        {
            DateFrom = new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        });

        page.TotalCount.Should().Be(2); // только два будущих события
    }
}