using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskNest.Core.Entities;

namespace TaskNest.Infrastructure.Data.Configurations;

public class TaskLabelConfiguration : IEntityTypeConfiguration<TaskLabel>
{
    public void Configure(EntityTypeBuilder<TaskLabel> builder)
    {
        builder.ToTable("TaskLabels");

        builder.HasIndex(e => new { e.TaskItemId, e.LabelId })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasOne(e => e.Label)
            .WithMany(e => e.TaskLabels)
            .HasForeignKey(e => e.LabelId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
