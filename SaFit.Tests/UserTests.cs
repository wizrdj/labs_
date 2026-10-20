using FluentAssertions;
using SaFit.Application.DTOs;
using SaFit.Application.Validators;
using SaFit.Domain;

namespace SaFit.Tests;

public class UserTests
{
    // --- доменный бизнес-метод CanFollow ---

    [Fact]
    public void CanFollow_other_user_is_true()
    {
        var user = new User("den", "Денис", new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc), UserCategory.All);
        user.CanFollow(Guid.NewGuid()).Should().BeTrue();
    }

    [Fact]
    public void CanFollow_self_is_false()
    {
        var user = new User("den", "Денис", new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc), UserCategory.All);
        user.CanFollow(user.Id).Should().BeFalse();
    }

    // --- валидатор с асинхронной проверкой уникальности ---

    private static CreateUserDto ValidDto() => new()
    {
        Username = "den",
        Name = "Денис",
        BirthDate = new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc),
        Category = UserCategory.All
    };

    [Fact]
    public async Task Validator_passes_when_username_free()
    {
        using var db = new SqliteTestDb();
        // "den" в seed отсутствует (там только "admin")
        var result = await new CreateUserDtoValidator(db.Context).ValidateAsync(ValidDto());

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task Validator_fails_when_username_taken()
    {
        using var db = new SqliteTestDb();
        var dto = ValidDto();
        dto.Username = "admin"; // есть в seed базы

        var result = await new CreateUserDtoValidator(db.Context).ValidateAsync(dto);

        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task Validator_fails_when_birthdate_in_future()
    {
        using var db = new SqliteTestDb();
        var dto = ValidDto();
        dto.BirthDate = DateTime.UtcNow.AddYears(1);

        var result = await new CreateUserDtoValidator(db.Context).ValidateAsync(dto);

        result.IsValid.Should().BeFalse();
    }
}