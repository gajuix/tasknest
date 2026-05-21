using AutoMapper;
using TaskNest.Application.DTOs.List;
using TaskNest.Application.DTOs.Task;
using ListEntity = TaskNest.Core.Entities.List;

namespace TaskNest.Application.Mappings;

public class ListMappingProfile : Profile
{
    public ListMappingProfile()
    {
        CreateMap<ListEntity, ListDto>()
            .ConstructUsing(s => new ListDto(s.Id, s.Name, s.Color, s.Position, s.WipLimit, s.BoardId))
            .ForAllMembers(opt => opt.Ignore());

        CreateMap<ListEntity, ListWithTasksDto>()
            .ConstructUsing((s, ctx) => new ListWithTasksDto(
                s.Id,
                s.Name,
                s.Color,
                s.Position,
                s.WipLimit,
                ctx.Mapper.Map<IReadOnlyList<TaskCardDto>>(s.Tasks)))
            .ForAllMembers(opt => opt.Ignore());
    }
}


