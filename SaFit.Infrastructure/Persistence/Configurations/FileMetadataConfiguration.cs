using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaFit.Domain;

namespace SaFit.Infrastructure.Persistence.Configurations;

public class FileMetadataConfiguration : IEntityTypeConfiguration<FileMetadata>
{
    public void Configure(EntityTypeBuilder<FileMetadata> builder)
    {
        builder.ToTable("Files");
        builder.HasKey(f => f.Id);

        builder.Property(f => f.FileName).IsRequired().HasMaxLength(100);
        builder.Property(f => f.OriginalFileName).IsRequired().HasMaxLength(255);
        builder.Property(f => f.ContentType).IsRequired().HasMaxLength(100);
        builder.Property(f => f.Path).IsRequired().HasMaxLength(300);
        builder.Property(f => f.Hash).IsRequired().HasMaxLength(64);   // SHA256 hex

        builder.HasIndex(f => f.Hash);                                  // дедупликация по хешу
        builder.HasIndex(f => new { f.UploadedBy, f.UploadedAt });      // список файлов пользователя по дате

        builder.HasOne(f => f.Uploader)
            .WithMany()
            .HasForeignKey(f => f.UploadedBy)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasQueryFilter(f => !f.IsDeleted);
        builder.Ignore(f => f.IsImage);
        builder.Ignore(f => f.IsExpired);
    }
}

public class OutfitAttachmentConfiguration : IEntityTypeConfiguration<OutfitAttachment>
{
    public void Configure(EntityTypeBuilder<OutfitAttachment> builder)
    {
        builder.HasKey(a => new { a.OutfitId, a.FileId });

        builder.HasOne(a => a.Outfit)
            .WithMany(o => o.Attachments)
            .HasForeignKey(a => a.OutfitId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(a => a.File)
            .WithMany(f => f.OutfitAttachments)
            .HasForeignKey(a => a.FileId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
