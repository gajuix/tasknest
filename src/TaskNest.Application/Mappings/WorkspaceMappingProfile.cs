using AutoMapper;
using TaskNest.Application.Common;
using TaskNest.Application.DTOs.Workspace;
using WorkspaceEntity = TaskNest.Core.Entities.Workspace;
using WorkspaceMemberEntity = TaskNest.Core.Entities.WorkspaceMember;

namespace TaskNest.Application.Mappings;

public class WorkspaceMappingProfile : Profile
{
    public WorkspaceMappingProfile()
    {
        // Positional record â†’ ConstructUsing zorunlu (AutoMapper v12 ForMember + record sorunu)
        // MyRole boÅŸ string; service katmanÄ± `with { MyRole = x }` ile override eder
        CreateMap<WorkspaceEntity, WorkspaceDto>()
            .ConstructUsing(s => new WorkspaceDto(
                s.Id,
                s.Name,
                s.Description,
                s.Color,
                s.Members.Count,
                s.Projects.Count,
                string.Empty,
                s.CreatedAt))
            .ForAllMembers(opt => opt.Ignore());

        CreateMap<WorkspaceEntity, WorkspaceDetailDto>()
            .ConstructUsing((s, ctx) => new WorkspaceDetailDto(
                s.Id,
                s.Name,
                s.Description,
                s.Color,
                s.CreatedByUserId,
                s.CreatedAt,
                s.Projects.Count,
                ctx.Mapper.Map<IReadOnlyList<WorkspaceMemberDto>>(s.Members)))
            .ForAllMembers(opt => opt.Ignore());

        CreateMap<WorkspaceMemberEntity, WorkspaceMemberDto>()
            .ConstructUsing((s, _) => new WorkspaceMemberDto(
                s.Id,
                s.UserId,
                s.User != null ? s.User.Email : string.Empty,
                s.User != null ? s.User.FirstName : string.Empty,
                s.User != null ? s.User.LastName : string.Empty,
                s.User != null ? (s.User.AvatarUrl ?? GravatarHelper.GetUrl(s.User.Email, 200)) : string.Empty,
                s.Role))
            .ForAllMembers(opt => opt.Ignore());
    }
}


