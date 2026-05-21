using AutoMapper;
using TaskNest.Application.Common;
using TaskNest.Application.DTOs.ActivityLog;
using TaskNest.Core.Entities;

namespace TaskNest.Application.Mappings;

public class ActivityLogMappingProfile : Profile
{
    public ActivityLogMappingProfile()
    {
        CreateMap<ActivityLog, ActivityLogDto>()
            .ConstructUsing((s, _) => new ActivityLogDto(
                s.Id,
                s.ActorUserId,
                s.ActorUser != null
                    ? $"{s.ActorUser.FirstName} {s.ActorUser.LastName}"
                    : string.Empty,
                s.ActorUser != null
                    ? (s.ActorUser.AvatarUrl ?? GravatarHelper.GetUrl(s.ActorUser.Email, 200))
                    : null,
                s.Action,
                s.EntityType,
                s.EntityId,
                s.ContextProjectId,
                s.ContextWorkspaceId,
                s.MetadataJson,
                s.CreatedAt))
            .ForAllMembers(opt => opt.Ignore());
    }
}


