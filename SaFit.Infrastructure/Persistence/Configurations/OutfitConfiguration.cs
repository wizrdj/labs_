namespace SaFit.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaFit.Domain;

public class OutfitConfiguration : IEntityTypeConfiguration<Outfit>
{
    public void Configure(EntityTypeBuilder<Outfit> builder)
    {
        builder.HasKey(x => x.Id);
        
        builder.HasOne(b => b.User)
            .WithMany(u => u.Outfits)
            .HasForeignKey(b => b.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(o => o.Event)
            .WithMany(e => e.Outfits)
            .HasForeignKey(o => o.EventId)
            .OnDelete(DeleteBehavior.SetNull);
        
        
        builder.Property(x => x.Caption)
            .IsRequired()
            .HasMaxLength(255);

        // Примечание: столбец WardrobeItemIds (uuid[]) пока остаётся — его заменяет таблица
        // OutfitItem. Старое представление снимем в Фазе 6, когда сервис начнёт писать OutfitItem.
    }
    
}