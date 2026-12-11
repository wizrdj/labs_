using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure; // DatabaseFacade — для явных транзакций
using SaFit.Domain;

namespace SaFit.Application.Interfaces;

// Контракт на контекст: сервисы просят ЭТО, а не конкретный AppDbContext из Infrastructure.
public interface IAppDbContext
{
    DbSet<User> Users { get; }
    DbSet<WardrobeItem> WardrobeItems { get; }
    DbSet<Outfit> Outfits { get; }
    DbSet<Event> Events { get; }
    DbSet<OutfitItem> OutfitItems { get; }
    DbSet<Role> Roles { get; }
    DbSet<UserRole> UserRoles { get; }
    DbSet<Follow> Follows { get; }

    // Лаба 4
    DbSet<UserSession> UserSessions { get; }
    DbSet<Permission> Permissions { get; }
    DbSet<RolePermission> RolePermissions { get; }
    DbSet<UserClaim> UserClaims { get; }
    DbSet<SecurityAuditLog> SecurityAuditLogs { get; }

    // Лаба 5
    DbSet<FileMetadata> Files { get; }
    DbSet<OutfitAttachment> OutfitAttachments { get; }
    DbSet<Notification> Notifications { get; }

    DatabaseFacade Database { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
