using AutoMapper;
using FluentAssertions;
using Moq;
using SaFit.Application.DTOs;
using SaFit.Application.Services;
using SaFit.Application.Validators;
using SaFit.Domain;

namespace SaFit.Tests;

public class OutfitServiceTests
{
    private readonly Mock<IOutfitRepository> _repo = new();
    private readonly Mock<IWardrobeItemRepository> _itemRepo = new();
    private readonly Mock<IMapper> _mapper = new();

    private OutfitService CreateSut() =>
        new OutfitService(
            _repo.Object, _itemRepo.Object, _mapper.Object,
            new CreateOutfitDtoValidator(), new UpdateOutfitDtoValidator());

    [Fact]
    public async Task GetByIdAsync_populates_only_related_items()
    {
        var item1 = new WardrobeItem(Guid.NewGuid(), "a.jpg", "red",   Category.Top, Season.Summer, Formality.Casual);
        var item2 = new WardrobeItem(Guid.NewGuid(), "b.jpg", "blue",  Category.Top, Season.Summer, Formality.Casual);
        var item3 = new WardrobeItem(Guid.NewGuid(), "c.jpg", "green", Category.Top, Season.Summer, Formality.Casual);
        var outfit = new Outfit(Guid.NewGuid(), null, new List<Guid> { item1.Id, item2.Id }, "лук");

        _repo.Setup(r => r.GetByIdAsync(outfit.Id)).ReturnsAsync(outfit);
        _itemRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<WardrobeItem> { item1, item2, item3 });
        _mapper.Setup(m => m.Map<OutfitResponseDto>(outfit)).Returns(new OutfitResponseDto { Id = outfit.Id });
        _mapper.Setup(m => m.Map<List<WardrobeItemListDto>>(It.IsAny<IEnumerable<WardrobeItem>>()))
               .Returns((IEnumerable<WardrobeItem> src) => src.Select(i => new WardrobeItemListDto { Id = i.Id }).ToList());

        var dto = await CreateSut().GetByIdAsync(outfit.Id);

        dto.Should().NotBeNull();
        dto!.Items.Should().HaveCount(2);
        dto.Items.Should().NotContain(i => i.Id == item3.Id);
    }

    [Fact]
    public async Task CreateAsync_valid_maps_saves_and_returns_dto()
    {
        var dto = new CreateOutfitDto
        {
            UserId = Guid.NewGuid(),
            WardrobeItemIds = new List<Guid> { Guid.NewGuid() },
            Caption = "лук"
        };
        var entity = new Outfit(dto.UserId, null, dto.WardrobeItemIds, dto.Caption);

        _mapper.Setup(m => m.Map<Outfit>(dto)).Returns(entity);
        _repo.Setup(r => r.CreateAsync(entity)).ReturnsAsync(entity);
        _itemRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<WardrobeItem>());
        _mapper.Setup(m => m.Map<OutfitResponseDto>(entity)).Returns(new OutfitResponseDto { Id = entity.Id });
        _mapper.Setup(m => m.Map<List<WardrobeItemListDto>>(It.IsAny<IEnumerable<WardrobeItem>>()))
               .Returns(new List<WardrobeItemListDto>());

        var result = await CreateSut().CreateAsync(dto);

        result.Id.Should().Be(entity.Id);
        _repo.Verify(r => r.CreateAsync(entity), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_missing_throws()
    {
        _repo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Outfit?)null);
        var dto = new UpdateOutfitDto { WardrobeItemIds = new List<Guid>(), Caption = "x" };

        var act = async () => await CreateSut().UpdateAsync(Guid.NewGuid(), dto);

        await act.Should().ThrowAsync<KeyNotFoundException>();
    }

    [Fact]
    public async Task GetPagedAsync_filters_by_user()
    {
        var user = Guid.NewGuid();
        var all = new List<Outfit>
        {
            new(user, null, new List<Guid>(), "a"),
            new(Guid.NewGuid(), null, new List<Guid>(), "b"),
            new(user, null, new List<Guid>(), "c"),
        };
        _repo.Setup(r => r.GetAllAsync()).ReturnsAsync(all);
        _mapper.Setup(m => m.Map<IEnumerable<OutfitListDto>>(It.IsAny<IEnumerable<Outfit>>()))
               .Returns((IEnumerable<Outfit> src) => src.Select(o => new OutfitListDto { Id = o.Id }).ToList());

        var page = await CreateSut().GetPagedAsync(new OutfitQueryParameters { UserId = user });

        page.TotalCount.Should().Be(2);
    }
}