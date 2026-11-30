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

public class WardrobeItemServiceTests
{
    private static readonly Guid AdminId = SqliteTestDb.AdminId;
    private static readonly Guid DenId = SqliteTestDb.DenId;

    // AutoMapper 16: MapperConfiguration требует ILoggerFactory
    private static IMapper Mapper() =>
        new MapperConfiguration(cfg => cfg.AddMaps(typeof(WardrobeItemProfile).Assembly), new LoggerFactory())
            .CreateMapper();

    private static WardrobeItemService Sut(SqliteTestDb db, ICurrentUser? user = null) =>
        new(db.Context, Mapper(), new CreateWardrobeItemDtoValidator(), new UpdateWardrobeItemDtoValidator(),
            user ?? FakeCurrentUser.Admin());

    private static CreateWardrobeItemDto ValidCreateDto() => new()
    {
        PhotoUrl = "shirt.jpg",
        Color = "red",
        Category = Category.Top,
        Season = Season.Summer,
        Formality = Formality.Casual
    };

    private static WardrobeItem Item(string color, Category cat, Guid? owner = null) =>
        new(owner ?? AdminId, $"{color}.jpg", color, cat, Season.Summer, Formality.Casual);

    [Fact]
    public async Task CreateAsync_sets_owner_from_current_user_not_from_dto()
    {
        using var db = new SqliteTestDb();
        var result = await Sut(db, FakeCurrentUser.Den()).CreateAsync(ValidCreateDto());

        result.UserId.Should().Be(DenId);   // владелец — тот, кто в токене
        (await db.Context.WardrobeItems.FindAsync(result.Id)).Should().NotBeNull();
    }

    [Fact]
    public async Task CreateAsync_invalid_throws_and_does_not_save()
    {
        using var db = new SqliteTestDb();
        var act = async () => await Sut(db).CreateAsync(new CreateWardrobeItemDto());

        await act.Should().ThrowAsync<FluentValidation.ValidationException>();
        db.Context.WardrobeItems.Count().Should().Be(0);
    }

    [Fact]
    public async Task GetByIdAsync_missing_returns_null()
    {
        using var db = new SqliteTestDb();
        (await Sut(db).GetByIdAsync(Guid.NewGuid())).Should().BeNull();
    }

    [Fact]
    public async Task GetByIdAsync_foreign_item_is_forbidden_for_regular_user()
    {
        using var db = new SqliteTestDb();
        var adminsItem = Item("red", Category.Top, AdminId);
        db.Context.WardrobeItems.Add(adminsItem);
        await db.Context.SaveChangesAsync();

        var act = async () => await Sut(db, FakeCurrentUser.Den()).GetByIdAsync(adminsItem.Id);

        await act.Should().ThrowAsync<ForbiddenAccessException>();
    }

    [Fact]
    public async Task GetByIdAsync_foreign_item_is_visible_to_admin()
    {
        using var db = new SqliteTestDb();
        var densItem = Item("red", Category.Top, DenId);
        db.Context.WardrobeItems.Add(densItem);
        await db.Context.SaveChangesAsync();

        (await Sut(db, FakeCurrentUser.Admin()).GetByIdAsync(densItem.Id)).Should().NotBeNull();
    }

    [Fact]
    public async Task UpdateAsync_missing_throws()
    {
        using var db = new SqliteTestDb();
        var dto = new UpdateWardrobeItemDto
        {
            PhotoUrl = "x.jpg", Color = "red",
            Category = Category.Top, Season = Season.Summer, Formality = Formality.Casual
        };
        var act = async () => await Sut(db).UpdateAsync(Guid.NewGuid(), dto);

        await act.Should().ThrowAsync<KeyNotFoundException>();
    }

    [Fact]
    public async Task GetAllAsync_regular_user_sees_only_own_items()
    {
        using var db = new SqliteTestDb();
        db.Context.WardrobeItems.AddRange(Item("red", Category.Top, DenId), Item("blue", Category.Top, AdminId));
        await db.Context.SaveChangesAsync();

        (await Sut(db, FakeCurrentUser.Den()).GetAllAsync()).Should().HaveCount(1);
        (await Sut(db, FakeCurrentUser.Admin()).GetAllAsync()).Should().HaveCount(2);
    }

    [Fact]
    public async Task BulkCreateAsync_reports_success_and_failure_per_item()
    {
        using var db = new SqliteTestDb();
        var input = new List<CreateWardrobeItemDto> { ValidCreateDto(), new CreateWardrobeItemDto() };

        var result = await Sut(db).BulkCreateAsync(input);

        result.TotalProcessed.Should().Be(2);
        result.SucceededCount.Should().Be(1);
        result.FailedCount.Should().Be(1);
    }

    [Fact]
    public async Task BulkDeleteAsync_deletes_existing()
    {
        using var db = new SqliteTestDb();
        var a = Item("red", Category.Top);
        var b = Item("blue", Category.Top);
        db.Context.WardrobeItems.AddRange(a, b);
        await db.Context.SaveChangesAsync();

        var result = await Sut(db).BulkDeleteAsync(new[] { a.Id, b.Id });

        result.SucceededCount.Should().Be(2);
        db.Context.WardrobeItems.Count().Should().Be(0);
    }

    [Fact]
    public async Task GetPagedAsync_filters_by_category()
    {
        using var db = new SqliteTestDb();
        db.Context.WardrobeItems.AddRange(
            Item("red", Category.Top), Item("blue", Category.Bottom), Item("green", Category.Top));
        await db.Context.SaveChangesAsync();

        var page = await Sut(db).GetPagedAsync(new WardrobeItemQueryParameters { Category = Category.Top });

        page.TotalCount.Should().Be(2);
    }

    [Fact]
    public async Task GetStatsByCategoryAsync_counts_per_category()
    {
        using var db = new SqliteTestDb();
        db.Context.WardrobeItems.AddRange(
            Item("red", Category.Top), Item("green", Category.Top), Item("blue", Category.Bottom));
        await db.Context.SaveChangesAsync();

        var stats = await Sut(db).GetStatsByCategoryAsync();

        stats.Single(s => s.Category == Category.Top).Count.Should().Be(2);
        stats.Single(s => s.Category == Category.Bottom).Count.Should().Be(1);
    }
}
