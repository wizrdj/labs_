using AutoMapper;
using FluentAssertions;
using Moq;
using SaFit.Application.DTOs;
using SaFit.Application.Services;
using SaFit.Application.Validators;
using SaFit.Domain;

namespace SaFit.Tests;

public class WardrobeItemServiceTests
{
    private readonly Mock<IWardrobeItemRepository> _repo = new();
    private readonly Mock<IMapper> _mapper = new();

    // валидаторы — настоящие (простые, без внешних зависимостей)
    private WardrobeItemService CreateSut() =>
        new WardrobeItemService(
            _repo.Object,
            _mapper.Object,
            new CreateWardrobeItemDtoValidator(),
            new UpdateWardrobeItemDtoValidator());

    private static CreateWardrobeItemDto ValidCreateDto() => new()
    {
        UserId = Guid.NewGuid(),
        PhotoUrl = "shirt.jpg",
        Color = "red",
        Category = Category.Top,
        Season = Season.Summer,
        Formality = Formality.Casual
    };

    [Fact]
    public async Task CreateAsync_valid_maps_saves_and_returns_dto()
    {
        var dto = ValidCreateDto();
        var entity = new WardrobeItem(dto.UserId, dto.PhotoUrl, dto.Color, dto.Category, dto.Season, dto.Formality);
        var response = new WardrobeItemResponseDto { Id = entity.Id, Color = "red" };

        _mapper.Setup(m => m.Map<WardrobeItem>(dto)).Returns(entity);
        _repo.Setup(r => r.CreateAsync(entity)).ReturnsAsync(entity);
        _mapper.Setup(m => m.Map<WardrobeItemResponseDto>(entity)).Returns(response);

        var sut = CreateSut();
        var result = await sut.CreateAsync(dto);

        result.Should().BeSameAs(response);
        _repo.Verify(r => r.CreateAsync(entity), Times.Once); // сервис реально сохранил
    }

    [Fact]
    public async Task CreateAsync_invalid_throws_and_does_not_save()
    {
        var dto = new CreateWardrobeItemDto(); // пустой -> невалиден

        var sut = CreateSut();
        var act = async () => await sut.CreateAsync(dto);

        await act.Should().ThrowAsync<FluentValidation.ValidationException>();
        _repo.Verify(r => r.CreateAsync(It.IsAny<WardrobeItem>()), Times.Never); // до репозитория не дошло
    }
    
    [Fact]
    public async Task GetByIdAsync_missing_returns_null()
    {
        _repo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((WardrobeItem?)null);

        var sut = CreateSut();
        var result = await sut.GetByIdAsync(Guid.NewGuid());

        result.Should().BeNull();
    }

    [Fact]
    public async Task UpdateAsync_missing_throws()
    {
        _repo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((WardrobeItem?)null);
        var dto = new UpdateWardrobeItemDto
        {
            PhotoUrl = "x.jpg", Color = "red",
            Category = Category.Top, Season = Season.Summer, Formality = Formality.Casual
        };

        var sut = CreateSut();
        var act = async () => await sut.UpdateAsync(Guid.NewGuid(), dto);

        await act.Should().ThrowAsync<KeyNotFoundException>();
    }

    [Fact]
    public async Task GetAllAsync_maps_all_items()
    {
        var all = new List<WardrobeItem>
        {
            new(Guid.NewGuid(), "a.jpg", "red", Category.Top, Season.Summer, Formality.Casual),
            new(Guid.NewGuid(), "b.jpg", "blue", Category.Top, Season.Summer, Formality.Casual),
        };
        _repo.Setup(r => r.GetAllAsync()).ReturnsAsync(all);
        _mapper.Setup(m => m.Map<IEnumerable<WardrobeItemListDto>>(It.IsAny<IEnumerable<WardrobeItem>>()))
               .Returns(new List<WardrobeItemListDto> { new(), new() });

        var sut = CreateSut();
        var result = await sut.GetAllAsync();

        result.Should().HaveCount(2);
    }

    [Fact]
    public async Task BulkCreateAsync_reports_success_and_failure_per_item()
    {
        // маппер и репозиторий обслуживают любой валидный dto
        _mapper.Setup(m => m.Map<WardrobeItem>(It.IsAny<CreateWardrobeItemDto>()))
               .Returns((CreateWardrobeItemDto d) => new WardrobeItem(d.UserId, d.PhotoUrl, d.Color, d.Category, d.Season, d.Formality));
        _repo.Setup(r => r.CreateAsync(It.IsAny<WardrobeItem>())).ReturnsAsync((WardrobeItem e) => e);
        _mapper.Setup(m => m.Map<WardrobeItemResponseDto>(It.IsAny<WardrobeItem>()))
               .Returns((WardrobeItem e) => new WardrobeItemResponseDto { Id = e.Id });

        var input = new List<CreateWardrobeItemDto>
        {
            ValidCreateDto(),               // пройдёт
            new CreateWardrobeItemDto(),    // пустой -> провалит валидацию
        };

        var sut = CreateSut();
        var result = await sut.BulkCreateAsync(input);

        result.TotalProcessed.Should().Be(2);
        result.SucceededCount.Should().Be(1);
        result.FailedCount.Should().Be(1);
    }

    [Fact]
    public async Task BulkDeleteAsync_reports_all_succeeded()
    {
        _repo.Setup(r => r.DeleteAsync(It.IsAny<Guid>())).Returns(Task.CompletedTask);

        var sut = CreateSut();
        var result = await sut.BulkDeleteAsync(new[] { Guid.NewGuid(), Guid.NewGuid() });

        result.TotalProcessed.Should().Be(2);
        result.SucceededCount.Should().Be(2);
        result.FailedCount.Should().Be(0);
    }

    [Fact]
    public async Task GetPagedAsync_filters_by_category()
    {
        var all = new List<WardrobeItem>
        {
            new(Guid.NewGuid(), "a.jpg", "red",  Category.Top,    Season.Summer, Formality.Casual),
            new(Guid.NewGuid(), "b.jpg", "blue", Category.Bottom, Season.Summer, Formality.Casual),
            new(Guid.NewGuid(), "c.jpg", "green",Category.Top,    Season.Summer, Formality.Casual),
        };
        _repo.Setup(r => r.GetAllAsync()).ReturnsAsync(all);
        _mapper.Setup(m => m.Map<IEnumerable<WardrobeItemListDto>>(It.IsAny<IEnumerable<WardrobeItem>>()))
               .Returns((IEnumerable<WardrobeItem> src) => src.Select(x => new WardrobeItemListDto { Id = x.Id }).ToList());

        var sut = CreateSut();
        var page = await sut.GetPagedAsync(new WardrobeItemQueryParameters { Category = Category.Top });

        page.TotalCount.Should().Be(2); // только две вещи категории Top
    }

    [Fact]
    public async Task GetPagedAsync_reports_total_and_page()
    {
        var all = new List<WardrobeItem>
        {
            new(Guid.NewGuid(), "a.jpg", "red",  Category.Top, Season.Summer, Formality.Casual),
            new(Guid.NewGuid(), "b.jpg", "blue", Category.Top, Season.Summer, Formality.Casual),
            new(Guid.NewGuid(), "c.jpg", "green",Category.Top, Season.Summer, Formality.Casual),
        };
        _repo.Setup(r => r.GetAllAsync()).ReturnsAsync(all);
        _mapper.Setup(m => m.Map<IEnumerable<WardrobeItemListDto>>(It.IsAny<IEnumerable<WardrobeItem>>()))
               .Returns(new List<WardrobeItemListDto> { new(), new() });

        var sut = CreateSut();
        var page = await sut.GetPagedAsync(new WardrobeItemQueryParameters { Page = 1, PageSize = 2 });

        page.TotalCount.Should().Be(3);
        page.PageNumber.Should().Be(1);
        page.TotalPages.Should().Be(2);
        page.HasNextPage.Should().BeTrue();
    }
}