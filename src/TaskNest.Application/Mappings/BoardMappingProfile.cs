using AutoMapper;
using TaskNest.Application.DTOs.Board;
using TaskNest.Application.DTOs.List;
using BoardEntity = TaskNest.Core.Entities.Board;

namespace TaskNest.Application.Mappings;

public class BoardMappingProfile : Profile
{
    public BoardMappingProfile()
    {
        CreateMap<BoardEntity, BoardDto>()
            .ConstructUsing(s => new BoardDto(
                s.Id, s.Name, s.Description, s.Position, s.ProjectId, s.CreatedAt))
            .ForAllMembers(opt => opt.Ignore());

        CreateMap<BoardEntity, BoardFullDto>()
            .ConstructUsing((s, ctx) => new BoardFullDto(
                s.Id,
                s.Name,
                s.Description,
                s.ProjectId,
                s.Project != null ? s.Project.Name : string.Empty,
                ctx.Mapper.Map<IReadOnlyList<ListWithTasksDto>>(s.Lists)))
            .ForAllMembers(opt => opt.Ignore());
    }
}


