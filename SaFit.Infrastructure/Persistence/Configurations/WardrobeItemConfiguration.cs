using SaFit.Domain;

namespace SaFit.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaFit;


public class WardrobeItemConfiguration : IEntityTypeConfiguration<WardrobeItem>
{
    public void Configure(EntityTypeBuilder<WardrobeItem> builder)
    {
        builder.HasKey(b => b.Id);

        builder.HasOne(b => b.User)              // у ЭТОЙ сущности (вещь) — один юзер
            .WithMany(u => u.WardrobeItems)   // у того юзера — много вещей
            .HasForeignKey(b => b.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        

        builder.Property(b => b.PhotoUrl)
            .IsRequired()
            .HasMaxLength(2000);
        
        builder.Property(b => b.Color)
            .IsRequired()
            .HasMaxLength(100);
        
        builder.Property(b => b.Category)
            .HasConversion<string>();
        
        builder.Property(b => b.Season)
            .HasConversion<string>();
        
        builder.Property(b => b.Formality)
            .HasConversion<string>();

        // Лаба 5: фото вещи — необязательная ссылка на файл; удалили файл → у вещи остался null.
        builder.HasOne(b => b.PhotoFile)
            .WithMany()
            .HasForeignKey(b => b.PhotoFileId)
            .OnDelete(DeleteBehavior.SetNull);

        // Составной индекс: частые выборки «вещи юзера по категории» (WHERE UserId = .. AND Category = ..).
        builder.HasIndex(b => new { b.UserId, b.Category });
    }
    
}
