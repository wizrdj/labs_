using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaFit.Domain;

namespace SaFit.Infrastructure.Persistence.Configurations;

public class UserSessionConfiguration : IEntityTypeConfiguration<UserSession>
{
    public void Configure(EntityTypeBuilder<UserSession> builder)
    {
        builder.HasKey(s => s.Id);
        builder.Property(s => s.RefreshTokenHash).IsRequired().HasMaxLength(128);
        builder.Property(s => s.DeviceInfo).IsRequired().HasMaxLength(300);
        builder.Property(s => s.IpAddress).IsRequired().HasMaxLength(64);

        // Поиск сессии при refresh идёт по хешу — индекс обязателен.
        builder.HasIndex(s => s.RefreshTokenHash).IsUnique();
        builder.HasIndex(s => new { s.UserId, s.IsRevoked });

        builder.HasOne(s => s.User)
            .WithMany(u => u.Sessions)
            .HasForeignKey(s => s.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Ignore(s => s.IsActive);
    }
}

public class UserClaimConfiguration : IEntityTypeConfiguration<UserClaim>
{
    public void Configure(EntityTypeBuilder<UserClaim> builder)
    {
        builder.HasKey(c => c.Id);
        builder.Property(c => c.ClaimType).IsRequired().HasMaxLength(100);
        builder.Property(c => c.ClaimValue).IsRequired().HasMaxLength(200);
        builder.HasIndex(c => new { c.UserId, c.ClaimType });

        builder.HasOne(c => c.User)
            .WithMany(u => u.Claims)
            .HasForeignKey(c => c.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // Seed: у демо-пользователя премиум-подписка — под policy RequirePremiumSubscription.
        var d = UserConfiguration.SeedDate;
        builder.HasData(new
        {
            Id = new Guid("66666666-6666-6666-6666-666666666601"),
            UserId = UserConfiguration.DemoUserId,
            ClaimType = "SubscriptionLevel",
            ClaimValue = "Premium",
            CreatedAt = d,
            UpdatedAt = d
        });
    }
}

public class SecurityAuditLogConfiguration : IEntityTypeConfiguration<SecurityAuditLog>
{
    public void Configure(EntityTypeBuilder<SecurityAuditLog> builder)
    {
        builder.HasKey(l => l.Id);
        builder.Property(l => l.EventType).HasConversion<string>().HasMaxLength(40);
        builder.Property(l => l.Email).HasMaxLength(200);
        builder.Property(l => l.IpAddress).IsRequired().HasMaxLength(64);
        builder.Property(l => l.UserAgent).IsRequired().HasMaxLength(500);
        builder.Property(l => l.Details).HasColumnType("text");

        // Запросы админа: по пользователю и по времени, по типу события.
        builder.HasIndex(l => new { l.UserId, l.Timestamp });
        builder.HasIndex(l => l.EventType);
        builder.HasIndex(l => l.Timestamp);
    }
}
