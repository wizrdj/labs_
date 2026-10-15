using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaFit.Domain;


namespace SaFit.Infrastructure.Persistence.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.HasKey(b => b.Id);

        builder.Property(b => b.Username)
            .IsRequired()
            .HasMaxLength(20);
        
        builder.HasIndex(b => b.Username).IsUnique();


        builder.Property(b => b.Name)
            .IsRequired()
            .HasMaxLength(30);
        
        builder.Property(b => b.Category)
            .HasConversion<string>();

        
    }

}