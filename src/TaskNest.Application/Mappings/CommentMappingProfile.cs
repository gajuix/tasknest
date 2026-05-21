using AutoMapper;
using TaskNest.Application.Common;
using TaskNest.Application.DTOs.Comment;
using TaskNest.Core.Entities;

namespace TaskNest.Application.Mappings;

public class CommentMappingProfile : Profile
{
    public CommentMappingProfile()
    {
        CreateMap<Comment, CommentDto>()
            .ConstructUsing((s, _) => new CommentDto(
                s.Id,
                s.TaskItemId,
                s.AuthorUserId,
                s.AuthorUser != null
                    ? $"{s.AuthorUser.FirstName} {s.AuthorUser.LastName}"
                    : string.Empty,
                s.AuthorUser != null
                    ? (s.AuthorUser.AvatarUrl ?? GravatarHelper.GetUrl(s.AuthorUser.Email, 200))
                    : string.Empty,
                s.Body,
                s.IsEdited,
                s.ReplyToCommentId,
                s.CreatedAt,
                s.UpdatedAt))
            .ForAllMembers(opt => opt.Ignore());
    }
}


