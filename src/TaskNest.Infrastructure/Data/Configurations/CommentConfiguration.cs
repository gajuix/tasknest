using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskNest.Core.Entities;

namespace TaskNest.Infrastructure.Data.Configurations;

public class CommentConfiguration : IEntityTypeConfiguration<Comment>
{
    public void Configure(EntityTypeBuilder<Comment> builder)
    {
        builder.ToTable("Comments");

        // nvarchar(max) — açıkça belirtilmese de EF Core varsayılanı; markdown içeriği için gerekli
        builder.Property(e => e.Body).IsRequired();

        builder.HasIndex(e => new { e.TenantId, e.TaskItemId, e.CreatedAt });

        // Self-referencing: yanıt silince ebeveyn silinmez
        builder.HasOne(e => e.ReplyToComment)
            .WithMany()
            .HasForeignKey(e => e.ReplyToCommentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
