using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskNest.Core.Entities;

namespace TaskNest.Infrastructure.Data.Configurations;

public class ProjectMemberConfiguration : IEntityTypeConfiguration<ProjectMember>
{
    public void Configure(EntityTypeBuilder<ProjectMember> builder)
    {
        builder.ToTable("ProjectMembers");

        builder.Property(e => e.Role).IsRequired().HasMaxLength(20);

        builder.HasIndex(e => new { e.ProjectId, e.UserId })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
    }
}
