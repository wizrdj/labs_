using Microsoft.EntityFrameworkCore; // ради DbSet<>
using Microsoft.EntityFrameworkCore.Infrastructure; // DatabaseFacade — для явных транзакций
using SaFit.Domain; // User, Event, Outfit, WardrobeItem объявлены здесь

namespace SaFit.Application.Interfaces;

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

    DatabaseFacade Database { get; } // доступ к BeginTransactionAsync и т.п.

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}