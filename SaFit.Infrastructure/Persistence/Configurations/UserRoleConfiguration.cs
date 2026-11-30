using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaFit.Domain;

namespace SaFit.Infrastructure.Persistence.Configurations;

public class UserRoleConfiguration : IEntityTypeConfiguration<UserRole>
{
    public void Configure(EntityTypeBuilder<UserRole> builder)
    {
        // Составной ключ из двух FK
        builder.HasKey(ur => new { ur.UserId, ur.RoleId });

        builder.HasOne(ur => ur.Role)
            .WithMany(r => r.UserRoles)
            .HasForeignKey(ur => ur.RoleId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(ur => ur.User)
            .WithMany(u => u.UserRoles)
            .HasForeignKey(ur => ur.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        var d = UserConfiguration.SeedDate;
        builder.HasData(
            new { UserId = UserConfiguration.AdminId,    RoleId = RoleConfiguration.AdminRoleId, AssignedAt = d, AssignedBy = (Guid?)null },
            new { UserId = UserConfiguration.DemoUserId, RoleId = RoleConfiguration.UserRoleId,  AssignedAt = d, AssignedBy = (Guid?)null });
    }
}
