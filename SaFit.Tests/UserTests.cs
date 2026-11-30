using FluentAssertions;
using SaFit.Domain;

namespace SaFit.Tests;

public class UserTests
{
    private static User NewUser() =>
        new("den@test.app", "den", "hash", "salt", "Денис", "Т", new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc), null, UserCategory.All);

    [Fact]
    public void CanFollow_other_user_is_true()
    {
        var user = NewUser();
        user.CanFollow(Guid.NewGuid()).Should().BeTrue();
    }

    [Fact]
    public void CanFollow_self_is_false()
    {
        var user = NewUser();
        user.CanFollow(user.Id).Should().BeFalse();
    }

    [Fact]
    public void New_user_is_active_and_not_confirmed()
    {
        var user = NewUser();
        user.IsActive.Should().BeTrue();
        user.IsEmailConfirmed.Should().BeFalse();
        user.CanLogin().Should().BeTrue();
    }

    [Fact]
    public void ConfirmEmail_accepts_only_matching_token()
    {
        var user = NewUser();
        user.SetEmailConfirmationToken("abc");

        user.ConfirmEmail("wrong").Should().BeFalse();
        user.IsEmailConfirmed.Should().BeFalse();

        user.ConfirmEmail("abc").Should().BeTrue();
        user.IsEmailConfirmed.Should().BeTrue();
        user.ConfirmEmail("abc").Should().BeFalse();   // одноразовый
    }

    [Fact]
    public void PasswordResetToken_expires()
    {
        var user = NewUser();
        user.SetPasswordResetToken("t", TimeSpan.FromMinutes(-1));   // уже истёк
        user.IsPasswordResetTokenValid("t").Should().BeFalse();

        user.SetPasswordResetToken("t", TimeSpan.FromMinutes(10));
        user.IsPasswordResetTokenValid("t").Should().BeTrue();
        user.IsPasswordResetTokenValid("other").Should().BeFalse();
    }

    [Fact]
    public void SoftDelete_blocks_login()
    {
        var user = NewUser();
        user.SoftDelete();
        user.IsDeleted.Should().BeTrue();
        user.CanLogin().Should().BeFalse();
    }

    [Fact]
    public void Age_is_computed_from_date_of_birth()
    {
        var user = NewUser();
        user.Age.Should().BeGreaterThanOrEqualTo(26);
    }
}
