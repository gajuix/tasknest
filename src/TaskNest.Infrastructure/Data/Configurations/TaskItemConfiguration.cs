using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskNest.Core.Entities;

namespace TaskNest.Infrastructure.Data.Configurations;

public class TaskItemConfiguration : IEntityTypeConfiguration<TaskItem>
{
    public void Configure(EntityTypeBuilder<TaskItem> builder)
    {
        builder.ToTable("TaskItems");

        builder.Property(e => e.Title).IsRequired().HasMaxLength(300);
        builder.Property(e => e.Position).HasColumnType("decimal(18,6)").IsRequired();
        builder.Property(e => e.ExternalUuid).HasMaxLength(36);

        // Board render için
        builder.HasIndex(e => new { e.TenantId, e.ListId, e.Position });
        // My Tasks sorgusu
        builder.HasIndex(e => new { e.TenantId, e.AssigneeUserId, e.IsCompleted });
        // Proje filtrelemesi
        builder.HasIndex(e => new { e.TenantId, e.ProjectId, e.IsCompleted });
        // Due-soon taraması
        builder.HasIndex(e => new { e.TenantId, e.DueDate });

        // Tenant başına benzersiz ExternalUuid
        builder.HasIndex(e => new { e.TenantId, e.ExternalUuid })
            .IsUnique()
            .HasFilter("[ExternalUuid] IS NOT NULL AND [IsDeleted] = 0");

        builder.HasOne(e => e.CreatedByUser)
            .WithMany()
            .HasForeignKey(e => e.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(e => e.Subtasks)
            .WithOne(e => e.TaskItem)
            .HasForeignKey(e => e.TaskItemId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(e => e.TaskLabels)
            .WithOne(e => e.TaskItem)
            .HasForeignKey(e => e.TaskItemId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(e => e.TimeEntries)
            .WithOne(e => e.TaskItem)
            .HasForeignKey(e => e.TaskItemId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(e => e.Comments)
            .WithOne(e => e.TaskItem)
            .HasForeignKey(e => e.TaskItemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(e => e.Attachments)
            .WithOne(e => e.TaskItem)
            .HasForeignKey(e => e.TaskItemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
