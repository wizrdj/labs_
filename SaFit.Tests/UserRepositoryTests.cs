using FluentAssertions;
using SaFit.Domain;
using SaFit.Infrastructure;

namespace SaFit.Tests;

public class UserRepositoryTests
{
    private static string TempFile() =>
        Path.Combine(Path.GetTempPath(), $"***REMOVED***-user-{Guid.NewGuid()}.json");

    private static User NewUser(string username = "den") =>
        new User(username, "Денис", new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc), UserCategory.All);

    [Fact]
    public async Task Create_then_GetById_returns_same_user()
    {
        var path = TempFile();
        var repo = new UserRepository(path);
        var created = await repo.CreateAsync(NewUser());

        var fetched = await repo.GetByIdAsync(created.Id);

        fetched.Should().NotBeNull();
        fetched!.Username.Should().Be("den");
        File.Delete(path);
    }

    [Fact]
    public async Task FindByUsername_returns_matching_user()
    {
        var path = TempFile();
        var repo = new UserRepository(path);
        await repo.CreateAsync(NewUser("den"));
        await repo.CreateAsync(NewUser("bogdan"));

        var found = await repo.FindByUsernameAsync("bogdan");

        found.Should().NotBeNull();
        found!.Username.Should().Be("bogdan");
        File.Delete(path);
    }

    [Fact]
    public async Task ExistsByUsername_true_when_present()
    {
        var path = TempFile();
        var repo = new UserRepository(path);
        await repo.CreateAsync(NewUser("den"));

        (await repo.ExistsByUsernameAsync("den")).Should().BeTrue();
        (await repo.ExistsByUsernameAsync("nobody")).Should().BeFalse();
        File.Delete(path);
    }
}