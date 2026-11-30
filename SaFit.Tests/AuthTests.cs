using AutoMapper;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using SaFit.Application.Common;
using SaFit.Application.DTOs;
using SaFit.Application.Mapping;
using SaFit.Application.Services;
using SaFit.Application.Validators;
using SaFit.Domain;
using SaFit.Infrastructure.Auth;

namespace SaFit.Tests;

public class PasswordHasherTests
{
    [Fact]
    public void Hash_is_not_the_password_and_verifies()
    {
        var hasher = new BcryptPasswordHasher();
        var salt = hasher.GenerateSalt();
        var hash = hasher.Hash("Str0ng!Pass", salt);

        hash.Should().NotContain("Str0ng!Pass");
        hash.Should().StartWith("$2");                       // формат BCrypt: $2a$/$2b$ + work factor + соль + хеш
        hasher.Verify("Str0ng!Pass", hash).Should().BeTrue();
        hasher.Verify("wrong", hash).Should().BeFalse();
    }

    [Fact]
    public void Same_password_different_salt_gives_different_hash()
    {
        var hasher = new BcryptPasswordHasher();
        var h1 = hasher.Hash("Str0ng!Pass", hasher.GenerateSalt());
        var h2 = hasher.Hash("Str0ng!Pass", hasher.GenerateSalt());
        h1.Should().NotBe(h2);   // радужные таблицы бесполезны
    }

    [Fact]
    public void Seed_admin_password_verifies()
    {
        // хеш из UserConfiguration.HasData
        new BcryptPasswordHasher()
            .Verify("Admin123!", "$2b$11$fo9omntNGtFnWUeRAuij1.h5xFP23ruzUxPdaccl3qSZst7cDsYZC")
            .Should().BeTrue();
    }
}

public class JwtTokenServiceTests
{
    private static User Den() =>
        new("den@***REMOVED***.app", "den", "h", "s", "Денис", "Т", new DateTime(2004, 5, 1, 0, 0, 0, DateTimeKind.Utc), null, UserCategory.Male);

    [Fact]
    public void Access_token_has_three_parts_and_expires_in_configured_minutes()
    {
        var svc = TestJwt.Service();
        var result = svc.GenerateAccessToken(Den(), new[] { "User" }, Array.Empty<UserClaim>());

        result.Token.Split('.').Should().HaveCount(3);   // header.payload.signature
        result.ExpiresAt.Should().BeCloseTo(DateTime.UtcNow.AddMinutes(15), TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void UserId_can_be_read_back_from_token()
    {
        var svc = TestJwt.Service();
        var user = Den();
        var token = svc.GenerateAccessToken(user, new[] { "User" }, Array.Empty<UserClaim>()).Token;

        svc.GetUserIdFromExpiredToken(token).Should().Be(user.Id);
    }

    [Fact]
    public void Token_signed_with_other_secret_is_rejected()
    {
        var other = TestJwt.Options();
        other.Secret = "another-secret-key-0123456789-another-secret-key";
        var foreign = new JwtTokenService(Microsoft.Extensions.Options.Options.Create(other));
        var token = foreign.GenerateAccessToken(Den(), Array.Empty<string>(), Array.Empty<UserClaim>()).Token;

        TestJwt.Service().GetUserIdFromExpiredToken(token).Should().BeNull();
        TestJwt.Service().GetUserIdFromExpiredToken("not.a.jwt").Should().BeNull();
    }

    [Fact]
    public void Refresh_token_is_random_and_hash_is_stable()
    {
        var svc = TestJwt.Service();
        var a = svc.GenerateRefreshToken();
        var b = svc.GenerateRefreshToken();

        a.Should().NotBe(b);
        svc.HashToken(a).Should().Be(svc.HashToken(a));
        svc.HashToken(a).Should().NotBe(a);
        svc.HashToken(a).Should().HaveLength(64);   // SHA256 в hex
    }
}

public class RegisterDtoValidatorTests
{
    private static RegisterDto Valid() => new()
    {
        Email = "new@example.com", Username = "new_user", Password = "Str0ng!Pass", ConfirmPassword = "Str0ng!Pass",
        FirstName = "Имя", LastName = "Фамилия", DateOfBirth = new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc)
    };

    [Fact]
    public async Task Valid_dto_passes()
    {
        using var db = new SqliteTestDb();
        (await new RegisterDtoValidator(db.Context).ValidateAsync(Valid())).IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("short1!")]        // < 8
    [InlineData("alllowercase1!")] // нет заглавной
    [InlineData("ALLUPPERCASE1!")] // нет строчной
    [InlineData("NoDigitsHere!")]  // нет цифры
    [InlineData("NoSpecial123")]   // нет спецсимвола
    public async Task Weak_password_fails(string password)
    {
        using var db = new SqliteTestDb();
        var dto = Valid();
        dto.Password = password; dto.ConfirmPassword = password;

        var result = await new RegisterDtoValidator(db.Context).ValidateAsync(dto);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Password");
    }

    [Fact]
    public async Task Taken_email_or_username_fails()
    {
        using var db = new SqliteTestDb();
        var dto = Valid();
        dto.Email = "admin@***REMOVED***.app";   // seed
        dto.Username = "den";            // seed

        var result = await new RegisterDtoValidator(db.Context).ValidateAsync(dto);
        result.Errors.Select(e => e.PropertyName).Should().Contain("Email").And.Contain("Username");
    }

    [Fact]
    public async Task Under_18_fails()
    {
        using var db = new SqliteTestDb();
        var dto = Valid();
        dto.DateOfBirth = DateTime.UtcNow.AddYears(-17);

        (await new RegisterDtoValidator(db.Context).ValidateAsync(dto)).IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task Mismatched_confirm_fails()
    {
        using var db = new SqliteTestDb();
        var dto = Valid();
        dto.ConfirmPassword = "Different1!";

        (await new RegisterDtoValidator(db.Context).ValidateAsync(dto)).IsValid.Should().BeFalse();
    }
}

public class AuthServiceTests
{
    private static IMapper Mapper() =>
        new MapperConfiguration(cfg => cfg.AddMaps(typeof(UserProfile).Assembly), new LoggerFactory()).CreateMapper();

    private static (AuthService Svc, RecordingAuditService Audit, RecordingEmailSender Email) Sut(SqliteTestDb db)
    {
        var audit = new RecordingAuditService();
        var email = new RecordingEmailSender();
        var svc = new AuthService(db.Context, Mapper(), new BcryptPasswordHasher(), TestJwt.Service(), email, audit,
            FakeCurrentUser.Anonymous(),
            new RegisterDtoValidator(db.Context), new LoginDtoValidator(), new ResetPasswordDtoValidator(),
            new ChangePasswordDtoValidator(), new ForgotPasswordDtoValidator());
        return (svc, audit, email);
    }

    private static RegisterDto Register() => new()
    {
        Email = "new@example.com", Username = "new_user", Password = "Str0ng!Pass", ConfirmPassword = "Str0ng!Pass",
        FirstName = "Имя", LastName = "Фамилия"
    };

    [Fact]
    public async Task Register_creates_user_with_User_role_and_sends_confirmation_email()
    {
        using var db = new SqliteTestDb();
        var (svc, audit, email) = Sut(db);

        var user = await svc.RegisterAsync(Register());

        user.Roles.Should().ContainSingle().Which.Should().Be(RoleNames.User);
        user.IsEmailConfirmed.Should().BeFalse();
        email.Sent.Should().ContainSingle(m => m.To == "new@example.com" && m.Body.Contains("confirm-email"));
        audit.Events.Should().Contain(e => e.Type == SecurityEventType.Register && e.Success);
    }

    [Fact]
    public async Task Login_with_seed_user_returns_tokens_and_creates_session()
    {
        using var db = new SqliteTestDb();
        var (svc, audit, _) = Sut(db);

        var response = await svc.LoginAsync(new LoginDto { EmailOrUsername = "den", Password = "User123!" });

        response.AccessToken.Should().NotBeNullOrEmpty();
        response.RefreshToken.Should().NotBeNullOrEmpty();
        response.User.Roles.Should().Contain(RoleNames.User);
        db.Context.UserSessions.Count(s => s.UserId == SqliteTestDb.DenId).Should().Be(1);
        db.Context.UserSessions.Single().RefreshTokenHash.Should().NotBe(response.RefreshToken);   // в базе хеш
        audit.Events.Should().Contain(e => e.Type == SecurityEventType.Login && e.Success);
    }

    [Fact]
    public async Task Login_by_email_also_works()
    {
        using var db = new SqliteTestDb();
        var (svc, _, _) = Sut(db);
        var response = await svc.LoginAsync(new LoginDto { EmailOrUsername = "DEN@***REMOVED***.app", Password = "User123!" });
        response.User.Username.Should().Be("den");
    }

    [Fact]
    public async Task Login_with_wrong_password_throws_401_and_logs_failed_login()
    {
        using var db = new SqliteTestDb();
        var (svc, audit, _) = Sut(db);

        var act = async () => await svc.LoginAsync(new LoginDto { EmailOrUsername = "den", Password = "nope" });

        await act.Should().ThrowAsync<AuthenticationException>();
        audit.Events.Should().Contain(e => e.Type == SecurityEventType.FailedLogin && !e.Success);
    }

    [Fact]
    public async Task Refresh_rotates_token_and_old_one_stops_working()
    {
        using var db = new SqliteTestDb();
        var (svc, audit, _) = Sut(db);
        var first = await svc.LoginAsync(new LoginDto { EmailOrUsername = "den", Password = "User123!" });

        var second = await svc.RefreshAsync(new RefreshTokenDto { AccessToken = first.AccessToken, RefreshToken = first.RefreshToken });

        second.RefreshToken.Should().NotBe(first.RefreshToken);
        db.Context.UserSessions.Count().Should().Be(1);   // та же сессия, ротация внутри

        // старый refresh больше не подходит
        var act = async () => await svc.RefreshAsync(new RefreshTokenDto { AccessToken = second.AccessToken, RefreshToken = first.RefreshToken });
        await act.Should().ThrowAsync<AuthenticationException>();
    }

    [Fact]
    public async Task Logout_revokes_all_sessions()
    {
        using var db = new SqliteTestDb();
        var (svc, _, _) = Sut(db);
        var login = await svc.LoginAsync(new LoginDto { EmailOrUsername = "den", Password = "User123!" });
        await svc.LoginAsync(new LoginDto { EmailOrUsername = "den", Password = "User123!" });   // второе устройство

        await svc.LogoutAsync(SqliteTestDb.DenId);

        db.Context.UserSessions.Where(s => s.UserId == SqliteTestDb.DenId).All(s => s.IsRevoked).Should().BeTrue();
        var act = async () => await svc.RefreshAsync(new RefreshTokenDto { AccessToken = login.AccessToken, RefreshToken = login.RefreshToken });
        await act.Should().ThrowAsync<AuthenticationException>();
    }

    [Fact]
    public async Task Forgot_then_reset_password_changes_hash_and_revokes_sessions()
    {
        using var db = new SqliteTestDb();
        var (svc, _, email) = Sut(db);
        await svc.LoginAsync(new LoginDto { EmailOrUsername = "den", Password = "User123!" });

        await svc.ForgotPasswordAsync(new ForgotPasswordDto { Email = "den@***REMOVED***.app" });
        var token = email.Sent.Single().Body.Split("token=")[1];

        await svc.ResetPasswordAsync(new ResetPasswordDto { Token = token, NewPassword = "N3w!Password", ConfirmNewPassword = "N3w!Password" });

        db.Context.UserSessions.All(s => s.IsRevoked).Should().BeTrue();
        var login = await svc.LoginAsync(new LoginDto { EmailOrUsername = "den", Password = "N3w!Password" });
        login.AccessToken.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task Forgot_password_for_unknown_email_does_not_reveal_anything()
    {
        using var db = new SqliteTestDb();
        var (svc, _, email) = Sut(db);

        await svc.ForgotPasswordAsync(new ForgotPasswordDto { Email = "nobody@example.com" });   // без исключения

        email.Sent.Should().BeEmpty();
    }

    [Fact]
    public async Task ChangePassword_requires_correct_current_password()
    {
        using var db = new SqliteTestDb();
        var (svc, _, _) = Sut(db);

        var bad = async () => await svc.ChangePasswordAsync(SqliteTestDb.DenId,
            new ChangePasswordDto { CurrentPassword = "wrong", NewPassword = "N3w!Password", ConfirmNewPassword = "N3w!Password" });
        await bad.Should().ThrowAsync<AuthenticationException>();

        await svc.ChangePasswordAsync(SqliteTestDb.DenId,
            new ChangePasswordDto { CurrentPassword = "User123!", NewPassword = "N3w!Password", ConfirmNewPassword = "N3w!Password" });
        (await svc.LoginAsync(new LoginDto { EmailOrUsername = "den", Password = "N3w!Password" })).Should().NotBeNull();
    }

    [Fact]
    public async Task ConfirmEmail_with_token_from_registration_email()
    {
        using var db = new SqliteTestDb();
        var (svc, _, email) = Sut(db);
        var user = await svc.RegisterAsync(Register());
        var token = email.Sent.Single().Body.Split("token=")[1];

        (await svc.ConfirmEmailAsync(user.Id, "wrong")).Should().BeFalse();
        (await svc.ConfirmEmailAsync(user.Id, token)).Should().BeTrue();
        (await db.Context.Users.FindAsync(user.Id))!.IsEmailConfirmed.Should().BeTrue();
    }
}
