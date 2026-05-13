using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskNest.Core.Entities;

namespace TaskNest.Infrastructure.Data.Configurations;

public class SubtaskConfiguration : IEntityTypeConfiguration<Subtask>
{
    public void Configure(EntityTypeBuilder<Subtask> builder)
    {
        builder.ToTable("Subtasks");

        builder.Property(e => e.Title).IsRequired().HasMaxLength(300);
        builder.Property(e => e.Position).HasColumnType("decimal(18,6)").IsRequired();

        builder.HasIndex(e => new { e.TenantId, e.TaskItemId, e.Position });
    }
}
