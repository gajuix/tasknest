using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ListEntity = TaskNest.Core.Entities.List;

namespace TaskNest.Infrastructure.Data.Configurations;

public class ListConfiguration : IEntityTypeConfiguration<ListEntity>
{
    public void Configure(EntityTypeBuilder<ListEntity> builder)
    {
        builder.ToTable("Lists");

        builder.Property(e => e.Name).IsRequired().HasMaxLength(50);
        builder.Property(e => e.Color).IsRequired().HasMaxLength(7);
        builder.Property(e => e.Position).HasColumnType("decimal(18,6)").IsRequired();

        builder.HasIndex(e => new { e.TenantId, e.BoardId, e.Position });

        builder.HasMany(e => e.Tasks)
            .WithOne(e => e.List)
            .HasForeignKey(e => e.ListId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
