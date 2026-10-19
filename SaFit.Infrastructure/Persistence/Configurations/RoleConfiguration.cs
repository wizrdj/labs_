namespace SaFit.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaFit.Domain;

public class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public RoleConfiguration()
    {
    }

    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.HasKey(e => e.Id);

        builder.Property(r => r.Name)
            .IsRequired()
            .HasMaxLength(50);
        
        builder.HasIndex(r => r.Name)
            .IsUnique();
        
        // фиксированная дата для seed (Utc — Postgres timestamptz этого требует)

        var seedDate = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
  
        builder.HasData(
            new Role("Admin") { Id = new Guid("11111111-1111-1111-1111-111111111111"), CreatedAt = seedDate, UpdatedAt = seedDate },
            new Role("User")  { Id = new Guid("22222222-2222-2222-2222-222222222222"), CreatedAt = seedDate, UpdatedAt = seedDate }
        );

    }
    
}