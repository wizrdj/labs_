using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaFit.Domain;

namespace SaFit.Infrastructure.Persistence.Configurations;

public class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public static readonly Guid AdminRoleId = new("11111111-1111-1111-1111-111111111111");
    public static readonly Guid UserRoleId = new("22222222-2222-2222-2222-222222222222");
    public static readonly Guid ModeratorRoleId = new("33333333-3333-3333-3333-333333333333");
    public static readonly Guid StylistRoleId = new("44444444-4444-4444-4444-444444444444");

    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Name).IsRequired().HasMaxLength(50);
        builder.Property(r => r.Description).IsRequired().HasMaxLength(200);
        builder.HasIndex(r => r.Name).IsUnique();

        var d = UserConfiguration.SeedDate;
        builder.HasData(
            new { Id = AdminRoleId,     Name = RoleNames.Admin,     Description = "Полный доступ: пользователи, роли, аудит", CreatedAt = d, UpdatedAt = d },
            new { Id = UserRoleId,      Name = RoleNames.User,      Description = "Обычный пользователь: свой гардероб и образы", CreatedAt = d, UpdatedAt = d },
            new { Id = ModeratorRoleId, Name = RoleNames.Moderator, Description = "Модерация образов в ленте", CreatedAt = d, UpdatedAt = d },
            new { Id = StylistRoleId,   Name = RoleNames.Stylist,   Description = "Стилист SaFit: публикует подборки, видит статистику", CreatedAt = d, UpdatedAt = d });
    }
}
