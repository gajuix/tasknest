using AutoMapper;
using TaskNest.Application.Common;
using TaskNest.Application.DTOs.Label;
using TaskNest.Application.DTOs.Task;
using TaskNest.Core.Entities;

namespace TaskNest.Application.Mappings;

public class TaskCardMappingProfile : Profile
{
    public TaskCardMappingProfile()
    {
        CreateMap<TaskItem, TaskCardDto>()
            .ConstructUsing((s, ctx) => new TaskCardDto(
                s.Id,
                s.Title,
                s.Priority.ToString(),
                s.DueDate,
                s.IsCompleted,
                s.Position,
                s.AssigneeUserId,
                s.AssigneeUser != null
                    ? $"{s.AssigneeUser.FirstName} {s.AssigneeUser.LastName[0]}."
                    : null,
                s.AssigneeUser != null
                    ? (s.AssigneeUser.AvatarUrl ?? GravatarHelper.GetUrl(s.AssigneeUser.Email, 200))
                    : null,
                s.Subtasks.Count,
                s.Subtasks.Count(sub => sub.IsCompleted),
                s.Comments.Count,
                s.Attachments.Count,
                ctx.Mapper.Map<IReadOnlyList<LabelDto>>(
                    s.TaskLabels.Select(tl => tl.Label).Where(l => l is not null))))
            .ForAllMembers(opt => opt.Ignore());
    }
}


