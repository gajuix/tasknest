using AutoMapper;
using TaskNest.Application.DTOs.TimeEntry;
using TaskNest.Core.Entities;

namespace TaskNest.Application.Mappings;

public class TimeEntryMappingProfile : Profile
{
    public TimeEntryMappingProfile()
    {
        CreateMap<TimeEntry, TimeEntryDto>()
            .ConstructUsing(s => new TimeEntryDto(
                s.Id, s.TaskItemId, s.UserId,
                s.StartedAt, s.EndedAt, s.DurationSeconds,
                s.Note,
                s.EndedAt == null, // IsRunning
                s.CreatedAt))
            .ForAllMembers(opt => opt.Ignore());
    }
}


