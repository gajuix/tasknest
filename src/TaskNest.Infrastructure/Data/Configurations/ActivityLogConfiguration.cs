using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskNest.Core.Entities;

namespace TaskNest.Infrastructure.Data.Configurations;

public class ActivityLogConfiguration : IEntityTypeConfiguration<ActivityLog>
{
    public void Configure(EntityTypeBuilder<ActivityLog> builder)
    {
        builder.ToTable("ActivityLogs");

        builder.Property(e => e.EntityType).IsRequired().HasMaxLength(50);

        // Proje aktivite akışı
        builder.HasIndex(e => new { e.TenantId, e.ContextProjectId, e.CreatedAt });
        // Kullanıcı aktivitesi
        builder.HasIndex(e => new { e.TenantId, e.ActorUserId, e.CreatedAt });

        builder.HasOne(e => e.ActorUser)
            .WithMany()
            .HasForeignKey(e => e.ActorUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
