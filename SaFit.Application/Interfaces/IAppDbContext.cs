using Microsoft.EntityFrameworkCore; // ради ровно одного типа — DbSet<>. Больше EF в Application не нужен.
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

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}