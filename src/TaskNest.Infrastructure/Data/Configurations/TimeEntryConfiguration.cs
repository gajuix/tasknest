using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskNest.Core.Entities;

namespace TaskNest.Infrastructure.Data.Configurations;

public class TimeEntryConfiguration : IEntityTypeConfiguration<TimeEntry>
{
    public void Configure(EntityTypeBuilder<TimeEntry> builder)
    {
        builder.ToTable("TimeEntries");

        builder.Property(e => e.Note).HasMaxLength(500);

        // Kullanıcının çalışan zamanlayıcısını bulmak için (EndedAt IS NULL)
        builder.HasIndex(e => new { e.TenantId, e.UserId, e.EndedAt });
        // Görev toplam süre hesabı
        builder.HasIndex(e => new { e.TenantId, e.TaskItemId });

        builder.HasOne(e => e.User)
            .WithMany()
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
