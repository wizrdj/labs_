using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaFit.Domain;

namespace SaFit.Infrastructure.Persistence.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    // Фиксированные Id и даты — требование HasData: seed запекается в миграцию и снапшот.
    public static readonly Guid AdminId = new("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    public static readonly Guid DemoUserId = new("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    public static readonly DateTime SeedDate = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.HasKey(u => u.Id);

        builder.Property(u => u.Email).IsRequired().HasMaxLength(200);
        builder.HasIndex(u => u.Email).IsUnique();

        builder.Property(u => u.Username).IsRequired().HasMaxLength(50);
        builder.HasIndex(u => u.Username).IsUnique();

        builder.Property(u => u.PasswordHash).IsRequired().HasMaxLength(200);
        builder.Property(u => u.PasswordSalt).IsRequired().HasMaxLength(100);
        builder.Property(u => u.FirstName).IsRequired().HasMaxLength(100);
        builder.Property(u => u.LastName).IsRequired().HasMaxLength(100);
        builder.Property(u => u.PhoneNumber).HasMaxLength(30);
        builder.Property(u => u.EmailConfirmationToken).HasMaxLength(200);
        builder.Property(u => u.PasswordResetToken).HasMaxLength(200);
        builder.Property(u => u.Category).HasConversion<string>().HasMaxLength(20);

        // Фильтр soft delete: удалённые не попадают ни в один запрос автоматически.
        builder.HasQueryFilter(u => !u.IsDeleted);

        // FullName и Age — вычисляемые свойства C#, в базе их нет.
        builder.Ignore(u => u.FullName);
        builder.Ignore(u => u.Age);

        // Seed: админ (Admin123!) и обычный пользователь (User123!). Хеши BCrypt — константы.
        builder.HasData(
            new
            {
                Id = AdminId,
                Email = "admin@***REMOVED***.app",
                Username = "admin",
                PasswordSalt = "$2b$11$fo9omntNGtFnWUeRAuij1.",
                PasswordHash = "$2b$11$fo9omntNGtFnWUeRAuij1.h5xFP23ruzUxPdaccl3qSZst7cDsYZC",
                FirstName = "Администратор",
                LastName = "SaFit",
                DateOfBirth = (DateTime?)new DateTime(1990, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                Category = UserCategory.All,
                IsEmailConfirmed = true,
                IsActive = true,
                IsDeleted = false,
                CreatedAt = SeedDate,
                UpdatedAt = SeedDate
            },
            new
            {
                Id = DemoUserId,
                Email = "den@***REMOVED***.app",
                Username = "den",
                PasswordSalt = "$2b$11$x7.oADFw5zK1g/xpRF9/ye",
                PasswordHash = "$2b$11$x7.oADFw5zK1g/xpRF9/yeq52qiC5BKTvnFsR1qH73xU1fB8mIssu",
                FirstName = "Денис",
                LastName = "Тестовый",
                DateOfBirth = (DateTime?)new DateTime(2004, 5, 1, 0, 0, 0, DateTimeKind.Utc),
                Category = UserCategory.Male,
                IsEmailConfirmed = true,
                IsActive = true,
                IsDeleted = false,
                CreatedAt = SeedDate,
                UpdatedAt = SeedDate
            });
    }
}
