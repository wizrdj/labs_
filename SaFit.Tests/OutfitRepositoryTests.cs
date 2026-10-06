using FluentAssertions;
using SaFit.Domain;
using SaFit.Infrastructure;

namespace SaFit.Tests;

public class OutfitRepositoryTests
{
    private static string TempFile() =>
        Path.Combine(Path.GetTempPath(), $"***REMOVED***-outfit-{Guid.NewGuid()}.json");

    private static Outfit NewOutfit(Guid? userId = null) =>
        new Outfit(userId ?? Guid.NewGuid(), null, new List<Guid> { Guid.NewGuid() }, "лук дня");

    [Fact]
    public async Task Create_then_GetById_returns_same_outfit()
    {
        var path = TempFile();
        var repo = new OutfitRepository(path);
        var created = await repo.CreateAsync(NewOutfit());

        var fetched = await repo.GetByIdAsync(created.Id);

        fetched.Should().NotBeNull();
        fetched!.Caption.Should().Be("лук дня");
        fetched.WardrobeItemIds.Should().HaveCount(1); // список id пережил сериализацию
        File.Delete(path);
    }

    [Fact]
    public async Task FindByUser_returns_only_that_users_outfits()
    {
        var path = TempFile();
        var repo = new OutfitRepository(path);
        var user = Guid.NewGuid();
        await repo.CreateAsync(NewOutfit(user));
        await repo.CreateAsync(NewOutfit(Guid.NewGuid()));

        var found = await repo.FindByUserAsync(user);

        found.Should().ContainSingle();
        found.Should().OnlyContain(x => x.UserId == user);
        File.Delete(path);
    }
}