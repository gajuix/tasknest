using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskNest.Core.Entities;

namespace TaskNest.Infrastructure.Data.Configurations;

public class WorkspaceMemberConfiguration : IEntityTypeConfiguration<WorkspaceMember>
{
    public void Configure(EntityTypeBuilder<WorkspaceMember> builder)
    {
        builder.ToTable("WorkspaceMembers");

        builder.Property(e => e.Role).IsRequired().HasMaxLength(20);

        builder.HasIndex(e => new { e.WorkspaceId, e.UserId })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
    }
}
