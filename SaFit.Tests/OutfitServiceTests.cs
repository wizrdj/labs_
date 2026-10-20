using AutoMapper;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using SaFit.Application.DTOs;
using SaFit.Application.Mapping;
using SaFit.Application.Services;
using SaFit.Application.Validators;
using SaFit.Domain;

namespace SaFit.Tests;

public class OutfitServiceTests
{
    private static readonly Guid AdminId = new("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

    private static IMapper Mapper() =>
        new MapperConfiguration(cfg => cfg.AddMaps(typeof(OutfitProfile).Assembly), new LoggerFactory())
            .CreateMapper();

    private static OutfitService Sut(SqliteTestDb db) =>
        new(Mapper(), new CreateOutfitDtoValidator(), new UpdateOutfitDtoValidator(), db.Context);

    private static WardrobeItem Item(string color, Category cat) =>
        new(AdminId, $"{color}.jpg", color, cat, Season.Summer, Formality.Casual);

    [Fact]
    public async Task CreateAsync_writes_outfit_items_with_position_and_returns_them()
    {
        using var db = new SqliteTestDb();
        var item1 = Item("red", Category.Top);
        var item2 = Item("blue", Category.Bottom);
        db.Context.WardrobeItems.AddRange(item1, item2);
        await db.Context.SaveChangesAsync();

        var dto = new CreateOutfitDto
        {
            UserId = AdminId,
            Caption = "лук",
            WardrobeItemIds = new List<Guid> { item1.Id, item2.Id }
        };

        var created = await Sut(db).CreateAsync(dto);

        created.Items.Should().HaveCount(2);
        created.WardrobeItemIds.Should().ContainInOrder(item1.Id, item2.Id); // порядок = Position
        db.Context.OutfitItems.Count().Should().Be(2);                        // реальные строки M2M
    }

    [Fact]
    public async Task GetByIdAsync_missing_returns_null()
    {
        using var db = new SqliteTestDb();
        (await Sut(db).GetByIdAsync(Guid.NewGuid())).Should().BeNull();
    }

    [Fact]
    public async Task UpdateAsync_missing_throws()
    {
        using var db = new SqliteTestDb();
        var dto = new UpdateOutfitDto { WardrobeItemIds = new List<Guid>(), Caption = "x" };

        var act = async () => await Sut(db).UpdateAsync(Guid.NewGuid(), dto);

        await act.Should().ThrowAsync<KeyNotFoundException>();
    }

    [Fact]
    public async Task GetPagedAsync_filters_by_user()
    {
        using var db = new SqliteTestDb();
        var other = new User("other", "Другой", new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc), UserCategory.All);
        db.Context.Users.Add(other);
        db.Context.Outfits.AddRange(
            new Outfit(AdminId, null, "a"),
            new Outfit(other.Id, null, "b"),
            new Outfit(AdminId, null, "c"));
        await db.Context.SaveChangesAsync();

        var page = await Sut(db).GetPagedAsync(new OutfitQueryParameters { UserId = AdminId });

        page.TotalCount.Should().Be(2); // только образы админа
    }
}