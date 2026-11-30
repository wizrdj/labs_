using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaFit.Domain;

namespace SaFit.Infrastructure.Persistence.Configurations;

public class PermissionConfiguration : IEntityTypeConfiguration<Permission>
{
    public static readonly Guid ModerateOutfits  = new("55555555-5555-5555-5555-555555555501");
    public static readonly Guid DeleteAnyOutfit  = new("55555555-5555-5555-5555-555555555502");
    public static readonly Guid ManageUsers      = new("55555555-5555-5555-5555-555555555503");
    public static readonly Guid ManageRoles      = new("55555555-5555-5555-5555-555555555504");
    public static readonly Guid ViewAuditLog     = new("55555555-5555-5555-5555-555555555505");
    public static readonly Guid PublishOutfit    = new("55555555-5555-5555-5555-555555555506");
    public static readonly Guid ViewStatistics   = new("55555555-5555-5555-5555-555555555507");

    public void Configure(EntityTypeBuilder<Permission> builder)
    {
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Name).IsRequired().HasMaxLength(100);
        builder.Property(p => p.Description).IsRequired().HasMaxLength(200);
        builder.Property(p => p.Category).IsRequired().HasMaxLength(50);
        builder.HasIndex(p => p.Name).IsUnique();

        var d = UserConfiguration.SeedDate;
        builder.HasData(
            new { Id = ModerateOutfits, Name = Permissions.CanModerateOutfits, Description = "Скрывать и править чужие образы", Category = "Outfits", CreatedAt = d, UpdatedAt = d },
            new { Id = DeleteAnyOutfit, Name = Permissions.CanDeleteAnyOutfit, Description = "Удалять любые образы",           Category = "Outfits", CreatedAt = d, UpdatedAt = d },
            new { Id = ManageUsers,     Name = Permissions.CanManageUsers,     Description = "Блокировать и удалять пользователей", Category = "Users", CreatedAt = d, UpdatedAt = d },
            new { Id = ManageRoles,     Name = Permissions.CanManageRoles,     Description = "Назначать и снимать роли",        Category = "Roles",   CreatedAt = d, UpdatedAt = d },
            new { Id = ViewAuditLog,    Name = Permissions.CanViewAuditLog,    Description = "Просматривать журнал безопасности", Category = "Audit", CreatedAt = d, UpdatedAt = d },
            new { Id = PublishOutfit,   Name = Permissions.CanPublishOutfit,   Description = "Публиковать образы в ленту",      Category = "Outfits", CreatedAt = d, UpdatedAt = d },
            new { Id = ViewStatistics,  Name = Permissions.CanViewStatistics,  Description = "Видеть статистику по категориям", Category = "Stats",   CreatedAt = d, UpdatedAt = d });
    }
}

public class RolePermissionConfiguration : IEntityTypeConfiguration<RolePermission>
{
    public void Configure(EntityTypeBuilder<RolePermission> builder)
    {
        builder.HasKey(rp => new { rp.RoleId, rp.PermissionId });

        builder.HasOne(rp => rp.Role)
            .WithMany(r => r.RolePermissions)
            .HasForeignKey(rp => rp.RoleId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(rp => rp.Permission)
            .WithMany(p => p.RolePermissions)
            .HasForeignKey(rp => rp.PermissionId)
            .OnDelete(DeleteBehavior.Cascade);

        var admin = RoleConfiguration.AdminRoleId;
        var moder = RoleConfiguration.ModeratorRoleId;
        var user  = RoleConfiguration.UserRoleId;
        var styl  = RoleConfiguration.StylistRoleId;

        builder.HasData(
            // Admin — всё
            new { RoleId = admin, PermissionId = PermissionConfiguration.ModerateOutfits },
            new { RoleId = admin, PermissionId = PermissionConfiguration.DeleteAnyOutfit },
            new { RoleId = admin, PermissionId = PermissionConfiguration.ManageUsers },
            new { RoleId = admin, PermissionId = PermissionConfiguration.ManageRoles },
            new { RoleId = admin, PermissionId = PermissionConfiguration.ViewAuditLog },
            new { RoleId = admin, PermissionId = PermissionConfiguration.PublishOutfit },
            new { RoleId = admin, PermissionId = PermissionConfiguration.ViewStatistics },
            // Moderator — модерация и статистика
            new { RoleId = moder, PermissionId = PermissionConfiguration.ModerateOutfits },
            new { RoleId = moder, PermissionId = PermissionConfiguration.DeleteAnyOutfit },
            new { RoleId = moder, PermissionId = PermissionConfiguration.ViewStatistics },
            // User — публикует свои образы
            new { RoleId = user,  PermissionId = PermissionConfiguration.PublishOutfit },
            // Stylist — публикует и видит статистику
            new { RoleId = styl,  PermissionId = PermissionConfiguration.PublishOutfit },
            new { RoleId = styl,  PermissionId = PermissionConfiguration.ViewStatistics });
    }
}
