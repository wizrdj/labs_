using FluentAssertions;
using SaFit.Application.Services;

namespace SaFit.Tests;

public class UserServiceTests
{
    [Fact]
    public async Task SetRolesAsync_WhenRoleMissing_RollsBack()
    {
        using var db = new SqliteTestDb();
        var service = new UserService(null!, null!, null!, db.Context);
        var adminId = new Guid("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        

        
        Func<Task> act = async () => await service.SetRolesAsync(
            adminId,
            new List<Guid> { new Guid("33333333-3333-3333-3333-333333333333") });
        
        await act.Should().ThrowAsync<KeyNotFoundException>();   // 2. FluentAssertions сам его вызовет и проверит
        
        var roles = db.Context.UserRoles
            .Where(ur => ur.UserId == adminId)
            .ToList();
        roles.Should().NotBeEmpty();
    }
    
    [Fact]
    public async Task SetRolesAsync_WhenRolesValid_ReplacesThem()
    {
        // arrange
        using var db = new SqliteTestDb();
        var service = new UserService(null!, null!, null!, db.Context);
        var adminId = new Guid("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var userRoleId = new Guid("22222222-2222-2222-2222-222222222222");
  
        // act
        await service.SetRolesAsync(adminId, new List<Guid> { userRoleId });

        // assert
        var roles = db.Context.UserRoles.Where(ur => ur.UserId == adminId).ToList();
        roles.Should().ContainSingle();
        roles.Single().RoleId.Should().Be(userRoleId);
    }

    
}