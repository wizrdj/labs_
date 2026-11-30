using System.Security.Claims;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using SaFit.API.Authorization;
using SaFit.Application.DTOs;
using SaFit.Domain;

namespace SaFit.Tests;

public class AuthorizationHandlerTests
{
    private static ClaimsPrincipal Principal(params Claim[] claims) =>
        new(new ClaimsIdentity(claims, "test"));

    [Fact]
    public async Task MinimumAge_succeeds_for_adult_and_fails_without_dob()
    {
        var requirement = new MinimumAgeRequirement(18);
        var handler = new MinimumAgeHandler();

        var adult = new AuthorizationHandlerContext(new[] { requirement },
            Principal(new Claim(ClaimTypes.DateOfBirth, "2000-01-01")), null);
        await handler.HandleAsync(adult);
        adult.HasSucceeded.Should().BeTrue();

        var child = new AuthorizationHandlerContext(new[] { requirement },
            Principal(new Claim(ClaimTypes.DateOfBirth, DateTime.UtcNow.AddYears(-10).ToString("yyyy-MM-dd"))), null);
        await handler.HandleAsync(child);
        child.HasSucceeded.Should().BeFalse();

        var noDob = new AuthorizationHandlerContext(new[] { requirement }, Principal(), null);
        await handler.HandleAsync(noDob);
        noDob.HasSucceeded.Should().BeFalse();
    }

    [Fact]
    public async Task ResourceOwner_allows_owner_admin_and_denies_others()
    {
        var requirement = new ResourceOwnerRequirement();
        var handler = new ResourceOwnerHandler();
        var ownerId = Guid.NewGuid();
        var resource = new OutfitResponseDto { UserId = ownerId };

        var owner = new AuthorizationHandlerContext(new[] { requirement },
            Principal(new Claim(ClaimTypes.NameIdentifier, ownerId.ToString())), resource);
        await handler.HandleAsync(owner);
        owner.HasSucceeded.Should().BeTrue();

        var admin = new AuthorizationHandlerContext(new[] { requirement },
            Principal(new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()), new Claim(ClaimTypes.Role, RoleNames.Admin)), resource);
        await handler.HandleAsync(admin);
        admin.HasSucceeded.Should().BeTrue();

        var stranger = new AuthorizationHandlerContext(new[] { requirement },
            Principal(new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString())), resource);
        await handler.HandleAsync(stranger);
        stranger.HasSucceeded.Should().BeFalse();
    }

    [Fact]
    public async Task Permission_is_checked_in_database_through_roles()
    {
        using var db = new SqliteTestDb();
        var handler = new PermissionHandler(db.Context);

        // admin → роль Admin → CanViewAuditLog (seed)
        var admin = new AuthorizationHandlerContext(new[] { new PermissionRequirement(Permissions.CanViewAuditLog) },
            Principal(new Claim(ClaimTypes.NameIdentifier, SqliteTestDb.AdminId.ToString())), null);
        await handler.HandleAsync(admin);
        admin.HasSucceeded.Should().BeTrue();

        // den → роль User → такого права нет
        var den = new AuthorizationHandlerContext(new[] { new PermissionRequirement(Permissions.CanViewAuditLog) },
            Principal(new Claim(ClaimTypes.NameIdentifier, SqliteTestDb.DenId.ToString())), null);
        await handler.HandleAsync(den);
        den.HasSucceeded.Should().BeFalse();
    }
}
