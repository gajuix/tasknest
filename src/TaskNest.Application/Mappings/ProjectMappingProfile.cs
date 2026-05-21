using AutoMapper;
using TaskNest.Application.Common;
using TaskNest.Application.DTOs.Project;
using ProjectEntity = TaskNest.Core.Entities.Project;
using ProjectMemberEntity = TaskNest.Core.Entities.ProjectMember;

namespace TaskNest.Application.Mappings;

public class ProjectMappingProfile : Profile
{
    public ProjectMappingProfile()
    {
        // Positional record â†’ ConstructUsing zorunlu (AutoMapper v12 ForMember + record sorunu)
        // TaskCount/CompletedTaskCount ve MyRole service'te override edilir
        CreateMap<ProjectEntity, ProjectDto>()
            .ConstructUsing(s => new ProjectDto(
                s.Id,
                s.Name,
                s.Description,
                s.Color,
                s.Icon,
                s.Status.ToString(),
                s.WorkspaceId,
                s.Workspace != null ? s.Workspace.Name : string.Empty,
                0,            // TaskCount â€” service'te override
                0,            // CompletedTaskCount â€” service'te override
                string.Empty, // MyRole â€” service'te override
                s.CreatedAt))
            .ForAllMembers(opt => opt.Ignore());

        CreateMap<ProjectEntity, ProjectDetailDto>()
            .ConstructUsing((s, ctx) => new ProjectDetailDto(
                s.Id,
                s.Name,
                s.Description,
                s.Color,
                s.Icon,
                s.Status.ToString(),
                s.WorkspaceId,
                s.Workspace != null ? s.Workspace.Name : string.Empty,
                s.StartDate,
                s.EndDate,
                s.CreatedAt,
                ctx.Mapper.Map<IReadOnlyList<ProjectMemberDto>>(s.Members)))
            .ForAllMembers(opt => opt.Ignore());

        CreateMap<ProjectMemberEntity, ProjectMemberDto>()
            .ConstructUsing((s, ctx) => new ProjectMemberDto(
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


