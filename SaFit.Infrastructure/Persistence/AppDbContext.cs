using System.Reflection;
using Microsoft.EntityFrameworkCore;
using SaFit.Application.Interfaces;
using SaFit.Domain;
namespace SaFit.Infrastructure.Persistence;

public class AppDbContext : DbContext, IAppDbContext
  {
      public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
      
      public DbSet<User> Users => Set<User>(); 
      public DbSet<WardrobeItem> WardrobeItems => Set<WardrobeItem>();
      public DbSet<Outfit> Outfits => Set<Outfit>();
      public DbSet<Event> Events => Set<Event>();
      public DbSet<OutfitItem> OutfitItems => Set<OutfitItem>();
      public DbSet<Role> Roles => Set<Role>();
      public DbSet<UserRole> UserRoles => Set<UserRole>();
      public DbSet<Follow> Follows => Set<Follow>();
      
      protected override void OnModelCreating(ModelBuilder modelBuilder)
      {
          modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
      }   
 }

