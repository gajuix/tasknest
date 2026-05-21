using AutoMapper;
using TaskNest.Application.Common;
using TaskNest.Application.DTOs.Notification;
using TaskNest.Core.Entities;

namespace TaskNest.Application.Mappings;

public class NotificationMappingProfile : Profile
{
    public NotificationMappingProfile()
    {
        CreateMap<Notification, NotificationDto>()
            .ConstructUsing((s, _) => new NotificationDto(
                s.Id,
                s.ActorUserId,
                s.ActorUser != null
                    ? $"{s.ActorUser.FirstName} {s.ActorUser.LastName}"
                    : null,
                s.ActorUser != null
                    ? (s.ActorUser.AvatarUrl ?? GravatarHelper.GetUrl(s.ActorUser.Email, 200))
                    : null,
                s.Type,
                s.Title,
                s.Body,
                s.Link,
                s.RelatedTaskItemId,
                s.RelatedProjectId,
                s.IsRead,
                s.ReadAt,
                s.CreatedAt))
            .ForAllMembers(opt => opt.Ignore());
    }
}


