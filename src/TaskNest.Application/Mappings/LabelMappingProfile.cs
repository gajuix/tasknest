using AutoMapper;
using TaskNest.Application.DTOs.Label;
using LabelEntity = TaskNest.Core.Entities.Label;

namespace TaskNest.Application.Mappings;

public class LabelMappingProfile : Profile
{
    public LabelMappingProfile()
    {
        CreateMap<LabelEntity, LabelDto>()
            .ConstructUsing(s => new LabelDto(s.Id, s.Name, s.Color, s.ProjectId))
            .ForAllMembers(opt => opt.Ignore());
    }
}


