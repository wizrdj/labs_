namespace SaFit.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaFit.Domain;

public class EventConfiguration : IEntityTypeConfiguration<Event>
{
    public void Configure(EntityTypeBuilder<Event> builder)
    {
        builder.HasKey(e => e.Id);

        builder.HasOne(b => b.User)
            .WithMany(u => u.Events)
            .HasForeignKey(b => b.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        
        
        
        builder.Property(e => e.Title)
            .IsRequired()
            .HasMaxLength(100);
        
        builder.Property(e => e.Type)
            .HasConversion<string>();
        
        builder.Property(e => e.DressCode)
            .HasMaxLength(100);

    }
}