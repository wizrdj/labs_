using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaFit.Domain;

namespace SaFit.Infrastructure.Persistence.Configurations;

public class FollowConfiguration : IEntityTypeConfiguration<Follow>
{
    public void Configure(EntityTypeBuilder<Follow> builder)
    {
        builder.HasKey(f => new { f.FollowerId, f.FollowingId });
  
        builder.HasOne(f => f.Follower)      // навигация
            .WithMany(u => u.Following)
            .HasForeignKey(b => b.FollowerId)
            .OnDelete(DeleteBehavior.Restrict);
      
        builder.HasOne(f => f.Following)
            .WithMany(b => b.Followers)
            .HasForeignKey(u => u.FollowingId)
            .OnDelete(DeleteBehavior.Restrict);

    }
    
}