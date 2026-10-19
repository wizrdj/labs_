namespace SaFit.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaFit.Domain;

public class OutfitItemConfiguration : IEntityTypeConfiguration<OutfitItem>
{
    public void Configure(EntityTypeBuilder<OutfitItem> builder)
    {
        // СОСТАВНОЙ ключ — анонимный объект из двух FK-полей
        builder.HasKey(oi => new {oi.WardrobeItemId, oi.OutfitId});
  
        // связь «образ → его строки»
        builder.HasOne(oi => oi.Outfit)
            .WithMany(u => u.Items)
            .HasForeignKey(u => u.OutfitId)
            .OnDelete(DeleteBehavior.Cascade);
  
        // связь «вещь → строки, где она участвует»
        builder.HasOne(oi => oi.WardrobeItem)
            .WithMany(b => b.OutfitItems)
            .HasForeignKey(b => b.WardrobeItemId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
