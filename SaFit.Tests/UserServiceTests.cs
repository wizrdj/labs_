using AutoMapper;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SaFit.Application.DTOs;
using SaFit.Application.Interfaces;
using SaFit.Application.Mapping;
using SaFit.Application.Services;
using SaFit.Application.Validators;
using SaFit.Domain;
using SaFit.Infrastructure.Auth;

namespace SaFit.Tests;

public class UserServiceTests
{
    private static IMapper Mapper() =>
        new MapperConfiguration(cfg => cfg.AddMaps(typeof(UserProfile).Assembly), new LoggerFactory())
            .CreateMapper();

    private static UserService Sut(SqliteTestDb db, ICurrentUser? user = null, RecordingAuditService? audit = null) =>
        new(db.Context, Mapper(), new CreateUserDtoValidator(db.Context), new UpdateUserDtoValidator(),
            new BcryptPasswordHasher(), user ?? FakeCurrentUser.Admin(), audit ?? new RecordingAuditService());

    [Fact]
    public async Task SetRolesAsync_WhenRoleMissing_RollsBack()
    {
        using var db = new SqliteTestDb();
        var service = Sut(db);
        var adminId = SqliteTestDb.AdminId;

        Func<Task> act = async () => await service.SetRolesAsync(
            adminId, new List<Guid> { new("99999999-9999-9999-9999-999999999999") });

        await act.Should().ThrowAsync<KeyNotFoundException>();

        var roles = db.Context.UserRoles.Where(ur => ur.UserId == adminId).ToList();
        roles.Should().NotBeEmpty();   // откат: роль Admin из seed осталась
    }

    [Fact]
    public async Task SetRolesAsync_WhenRolesValid_ReplacesThem_and_logs()
    {
        using var db = new SqliteTestDb();
        var audit = new RecordingAuditService();
        var service = Sut(db, audit: audit);
        var adminId = SqliteTestDb.AdminId;

        await service.SetRolesAsync(adminId, new List<Guid> { SqliteTestDb.UserRoleId });

        var roles = db.Context.UserRoles.Where(ur => ur.UserId == adminId).ToList();
        roles.Should().ContainSingle();
        roles.Single().RoleId.Should().Be(SqliteTestDb.UserRoleId);
        audit.Events.Should().Contain(e => e.Type == SecurityEventType.RoleAssigned)
                    .And.Contain(e => e.Type == SecurityEventType.RoleRevoked);
    }

    [Fact]
    public async Task CreateAsync_by_admin_hashes_password_and_assigns_user_role()
    {
        using var db = new SqliteTestDb();
        var dto = new CreateUserDto
        {
            Email = "New@Example.com", Username = "newbie", Password = "Str0ng!Pass",
            FirstName = "Новый", LastName = "Пользователь", Category = UserCategory.All
        };

        var created = await Sut(db).CreateAsync(dto);

        var entity = await db.Context.Users.FindAsync(created.Id);
        entity!.Email.Should().Be("new@example.com");          // email нормализуется
        entity.PasswordHash.Should().NotContain("Str0ng!Pass"); // пароль не хранится
        new BcryptPasswordHasher().Verify("Str0ng!Pass", entity.PasswordHash).Should().BeTrue();
        created.Roles.Should().ContainSingle().Which.Should().Be(RoleNames.User);
    }

    [Fact]
    public async Task UpdateAsync_other_users_profile_is_forbidden_for_regular_user()
    {
        using var db = new SqliteTestDb();
        var dto = new UpdateUserDto { FirstName = "X", LastName = "Y", Category = UserCategory.All };

        var act = async () => await Sut(db, FakeCurrentUser.Den()).UpdateAsync(SqliteTestDb.AdminId, dto);

        await act.Should().ThrowAsync<SaFit.Application.Common.ForbiddenAccessException>();
    }

    [Fact]
    public async Task DeleteAsync_is_soft_delete_and_hides_user_from_queries()
    {
        using var db = new SqliteTestDb();
        await Sut(db).DeleteAsync(SqliteTestDb.DenId);

        // глобальный фильтр HasQueryFilter(!IsDeleted) прячет строку
        (await Sut(db).GetByIdAsync(SqliteTestDb.DenId)).Should().BeNull();
        db.Context.Users.IgnoreQueryFilters().Count(u => u.Id == SqliteTestDb.DenId).Should().Be(1);
    }

    [Fact]
    public async Task SetBlockedAsync_revokes_sessions()
    {
        using var db = new SqliteTestDb();
        db.Context.UserSessions.Add(new UserSession(SqliteTestDb.DenId, "hash", DateTime.UtcNow.AddDays(1), "ua", "ip"));
        await db.Context.SaveChangesAsync();

        await Sut(db).SetBlockedAsync(SqliteTestDb.DenId, true);

        db.Context.UserSessions.Single().IsRevoked.Should().BeTrue();
        (await db.Context.Users.FindAsync(SqliteTestDb.DenId))!.IsActive.Should().BeFalse();
    }
}
