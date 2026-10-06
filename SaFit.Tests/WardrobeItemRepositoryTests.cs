using FluentAssertions;
using SaFit.Domain;
using SaFit.Infrastructure;

namespace SaFit.Tests;

public class WardrobeItemRepositoryTests
{
    // каждый тест — свой временный файл, чтобы тесты не мешали друг другу
    private static string TempFile() =>
        Path.Combine(Path.GetTempPath(), $"***REMOVED***-test-{Guid.NewGuid()}.json");

    private static WardrobeItem NewItem(Guid? userId = null, string color = "red") =>
        new WardrobeItem(userId ?? Guid.NewGuid(), "photo.jpg", color,
            Category.Top, Season.Summer, Formality.Casual);

    [Fact]
    public async Task Create_then_GetById_returns_same_item()
    {
        var path = TempFile();
        var repo = new WardrobeItemRepository(path);
        var item = NewItem();

        var created = await repo.CreateAsync(item);
        var fetched = await repo.GetByIdAsync(created.Id);

        fetched.Should().NotBeNull();
        fetched!.Id.Should().Be(created.Id);
        fetched.Color.Should().Be("red");

        File.Delete(path);
    }

    [Fact]
    public async Task GetById_missing_returns_null()
    {
        var path = TempFile();
        var repo = new WardrobeItemRepository(path);

        var fetched = await repo.GetByIdAsync(Guid.NewGuid());

        fetched.Should().BeNull();
        File.Delete(path);
    }

    [Fact]
    public async Task GetAll_returns_all_created()
    {
        var path = TempFile();
        var repo = new WardrobeItemRepository(path);
        await repo.CreateAsync(NewItem());
        await repo.CreateAsync(NewItem());

        var all = await repo.GetAllAsync();

        all.Should().HaveCount(2);
        File.Delete(path);
    }

    [Fact]
    public async Task Update_changes_fields_and_keeps_id()
    {
        var path = TempFile();
        var repo = new WardrobeItemRepository(path);
        var created = await repo.CreateAsync(NewItem(color: "red"));

        created.UpdateDetails("new.jpg", "blue", Category.Bottom, Season.Winter, Formality.Formal);
        var updated = await repo.UpdateAsync(created);
        var fetched = await repo.GetByIdAsync(created.Id);

        updated.Id.Should().Be(created.Id);
        fetched!.Color.Should().Be("blue");
        fetched.Category.Should().Be(Category.Bottom);
        File.Delete(path);
    }

    [Fact]
    public async Task Update_missing_throws()
    {
        var path = TempFile();
        var repo = new WardrobeItemRepository(path);
        var orphan = NewItem(); // никогда не сохраняли

        var act = async () => await repo.UpdateAsync(orphan);

        await act.Should().ThrowAsync<KeyNotFoundException>();
        File.Delete(path);
    }

    [Fact]
    public async Task Delete_removes_item()
    {
        var path = TempFile();
        var repo = new WardrobeItemRepository(path);
        var created = await repo.CreateAsync(NewItem());

        await repo.DeleteAsync(created.Id);
        var fetched = await repo.GetByIdAsync(created.Id);

        fetched.Should().BeNull();
        File.Delete(path);
    }

    [Fact]
    public async Task FindByUser_returns_only_that_users_items()
    {
        var path = TempFile();
        var repo = new WardrobeItemRepository(path);
        var user = Guid.NewGuid();
        await repo.CreateAsync(NewItem(userId: user));
        await repo.CreateAsync(NewItem(userId: user));
        await repo.CreateAsync(NewItem(userId: Guid.NewGuid())); // чужой

        var found = await repo.FindByUserAsync(user);

        found.Should().HaveCount(2);
        found.Should().OnlyContain(x => x.UserId == user);
        File.Delete(path);
    }

    [Fact]
    public async Task Create_is_threadsafe_under_parallel_writes()
    {
        var path = TempFile();
        var repo = new WardrobeItemRepository(path);

        // 20 одновременных создателей. Без семафора read-modify-write гонялись бы и теряли записи.
        var tasks = Enumerable.Range(0, 20).Select(_ => repo.CreateAsync(NewItem()));
        await Task.WhenAll(tasks);

        var all = await repo.GetAllAsync();
        all.Should().HaveCount(20); // ровно 20 — ничего не потерялось

        File.Delete(path);
    }
}