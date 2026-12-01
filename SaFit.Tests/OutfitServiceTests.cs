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

public class OutfitServiceTests
{
    private static readonly Guid AdminId = SqliteTestDb.AdminId;
    private static readonly Guid DenId = SqliteTestDb.DenId;

    private static IMapper Mapper() =>
        new MapperConfiguration(cfg => cfg.AddMaps(typeof(OutfitProfile).Assembly), new LoggerFactory())
            .CreateMapper();

    private static OutfitService Sut(SqliteTestDb db, ICurrentUser? user = null) =>
        new(db.Context, Mapper(), new CreateOutfitDtoValidator(), new UpdateOutfitDtoValidator(), user ?? FakeCurrentUser.Den());

    private static WardrobeItem Item(string color, Category cat, Guid? owner = null) =>
        new(owner ?? DenId, $"{color}.jpg", color, cat, Season.Summer, Formality.Casual);

    [Fact]
    public async Task CreateAsync_writes_outfit_items_with_position_and_returns_them()
    {
        using var db = new SqliteTestDb();
        var item1 = Item("red", Category.Top);
        var item2 = Item("blue", Category.Bottom);
        db.Context.WardrobeItems.AddRange(item1, item2);
        await db.Context.SaveChangesAsync();

        var dto = new CreateOutfitDto { Caption = "лук", WardrobeItemIds = new List<Guid> { item1.Id, item2.Id } };

        var created = await Sut(db).CreateAsync(dto);

        created.UserId.Should().Be(DenId);
        created.Items.Should().HaveCount(2);
        created.WardrobeItemIds.Should().ContainInOrder(item1.Id, item2.Id); // порядок = Position
        db.Context.OutfitItems.Count().Should().Be(2);
    }

    [Fact]
    public async Task CreateAsync_with_foreign_item_is_forbidden()
    {
        using var db = new SqliteTestDb();
        var adminsItem = Item("red", Category.Top, AdminId);
        db.Context.WardrobeItems.Add(adminsItem);
        await db.Context.SaveChangesAsync();

        var dto = new CreateOutfitDto { Caption = "чужое", WardrobeItemIds = new List<Guid> { adminsItem.Id } };
        var act = async () => await Sut(db, FakeCurrentUser.Den()).CreateAsync(dto);

        await act.Should().ThrowAsync<ForbiddenAccessException>();
        db.Context.Outfits.Count().Should().Be(0);
    }

    private static FileMetadata ImageFile(Guid owner, long size = 123) =>
        new("g.png", "g.png", "image/png", size, owner, $"2026/12/01/{Guid.NewGuid()}.png", new string('A', 64), false, null);

    [Fact]
    public async Task CreateAsync_attaches_own_images_and_returns_them_in_response()
    {
        using var db = new SqliteTestDb();
        var file = ImageFile(DenId, size: 555);
        db.Context.Files.Add(file);
        await db.Context.SaveChangesAsync();

        var dto = new CreateOutfitDto { Caption = "с фото", ImageIds = new List<Guid> { file.Id } };
        var created = await Sut(db).CreateAsync(dto);

        created.Images.Should().HaveCount(1);
        created.Images[0].FileId.Should().Be(file.Id);
        created.Images[0].FileSize.Should().Be(555);
        created.Images[0].FileType.Should().Be("image");
        db.Context.OutfitAttachments.Count().Should().Be(1);
    }

    [Fact]
    public async Task CreateAsync_with_foreign_image_is_forbidden()
    {
        using var db = new SqliteTestDb();
        var adminFile = ImageFile(AdminId);
        db.Context.Files.Add(adminFile);
        await db.Context.SaveChangesAsync();

        var dto = new CreateOutfitDto { Caption = "чужое фото", ImageIds = new List<Guid> { adminFile.Id } };
        var act = async () => await Sut(db, FakeCurrentUser.Den()).CreateAsync(dto);

        await act.Should().ThrowAsync<ForbiddenAccessException>();
        db.Context.Outfits.Count().Should().Be(0);
        db.Context.OutfitAttachments.Count().Should().Be(0);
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
    public async Task UpdateAsync_rolls_back_when_item_missing()
    {
        using var db = new SqliteTestDb();
        var item = Item("red", Category.Top);
        db.Context.WardrobeItems.Add(item);
        var outfit = new Outfit(DenId, null, "лук");
        db.Context.Outfits.Add(outfit);
        db.Context.OutfitItems.Add(new OutfitItem(outfit.Id, item.Id, 0));
        await db.Context.SaveChangesAsync();

        var dto = new UpdateOutfitDto { Caption = "новый", WardrobeItemIds = new List<Guid> { Guid.NewGuid() } };
        var act = async () => await Sut(db).UpdateAsync(outfit.Id, dto);

        await act.Should().ThrowAsync<KeyNotFoundException>();
        db.Context.OutfitItems.Count(oi => oi.OutfitId == outfit.Id).Should().Be(1); // старый состав на месте — откат
    }

    [Fact]
    public async Task DeleteAsync_foreign_outfit_is_forbidden_but_admin_can()
    {
        using var db = new SqliteTestDb();
        var outfit = new Outfit(AdminId, null, "админский");
        db.Context.Outfits.Add(outfit);
        await db.Context.SaveChangesAsync();

        var act = async () => await Sut(db, FakeCurrentUser.Den()).DeleteAsync(outfit.Id);
        await act.Should().ThrowAsync<ForbiddenAccessException>();

        await Sut(db, FakeCurrentUser.Admin()).DeleteAsync(outfit.Id);
        db.Context.Outfits.Count().Should().Be(0);
    }

    [Fact]
    public async Task GetPagedAsync_filters_by_user()
    {
        using var db = new SqliteTestDb();
        db.Context.Outfits.AddRange(
            new Outfit(AdminId, null, "a"),
            new Outfit(DenId, null, "b"),
            new Outfit(AdminId, null, "c"));
        await db.Context.SaveChangesAsync();

        var page = await Sut(db).GetPagedAsync(new OutfitQueryParameters { UserId = AdminId });

        page.TotalCount.Should().Be(2);
    }
}
