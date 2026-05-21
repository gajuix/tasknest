using AutoMapper;
using TaskNest.Application.DTOs.Subtask;
using TaskNest.Core.Entities;

namespace TaskNest.Application.Mappings;

public class SubtaskMappingProfile : Profile
{
    public SubtaskMappingProfile()
    {
        CreateMap<Subtask, SubtaskDto>()
            .ConstructUsing(s => new SubtaskDto(
                s.Id, s.TaskItemId, s.Title, s.Position,
                s.IsCompleted, s.CompletedAt, s.CreatedAt))
            .ForAllMembers(opt => opt.Ignore());
    }
}


