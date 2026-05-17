using AutoMapper;
using TaskNest.Application.Common;
using TaskNest.Application.DTOs.Label;
using TaskNest.Application.DTOs.Task;
using TaskNest.Core.Entities;
using TaskItemEntity = TaskNest.Core.Entities.TaskItem;

namespace TaskNest.Application.Mappings;

public class TaskMappingProfile : Profile
{
    public TaskMappingProfile()
    {
        // Pozisyonel record → ConstructUsing zorunlu (AutoMapper v12 dersi)
        CreateMap<TaskItemEntity, TaskDto>()
            .ConstructUsing((s, ctx) => new TaskDto(
                s.Id,
                s.Title,
                s.Description,
                s.Priority.ToString(),
                s.DueDate,
                s.IsCompleted,
                s.CompletedAt,
                s.Position,
                s.ListId,
                s.ProjectId,
                s.ExternalUuid,
                s.AssigneeUserId,
                s.AssigneeUser != null
                    ? $"{s.AssigneeUser.FirstName} {s.AssigneeUser.LastName[0]}."
                    : null,
                s.AssigneeUser != null
                    ? (s.AssigneeUser.AvatarUrl ?? GravatarHelper.GetUrl(s.AssigneeUser.Email, 200))
                    : null,
                s.EstimatedMinutes,
                s.TaskLabels
                    .Where(tl => !tl.IsDeleted && tl.Label != null)
                    .Select(tl => new LabelDto(tl.Label!.Id, tl.Label.Name, tl.Label.Color, tl.Label.ProjectId))
                    .ToList(),
                s.CreatedAt));

        CreateMap<TaskItemEntity, TaskDetailDto>()
            .ConstructUsing((s, _) => new TaskDetailDto(
                s.Id,
                s.Title,
                s.Description,
                s.Priority.ToString(),
                s.DueDate,
                s.IsCompleted,
                s.CompletedAt,
                s.Position,
                s.ListId,
                s.ProjectId,
                s.ExternalUuid,
                s.AssigneeUserId,
                s.AssigneeUser != null
                    ? $"{s.AssigneeUser.FirstName} {s.AssigneeUser.LastName[0]}."
                    : null,
                s.AssigneeUser != null
                    ? (s.AssigneeUser.AvatarUrl ?? GravatarHelper.GetUrl(s.AssigneeUser.Email, 200))
                    : null,
                s.CreatedByUserId,
                s.CreatedByUser != null
                    ? $"{s.CreatedByUser.FirstName} {s.CreatedByUser.LastName}"
                    : string.Empty,
                s.EstimatedMinutes,
                s.TaskLabels
                    .Where(tl => !tl.IsDeleted && tl.Label != null)
                    .Select(tl => new LabelDto(tl.Label!.Id, tl.Label.Name, tl.Label.Color, tl.Label.ProjectId))
                    .ToList(),
                s.Subtasks
                    .Where(st => !st.IsDeleted)
                    .OrderBy(st => st.Position)
                    .Select(st => new SubtaskSummaryDto(st.Id, st.Title, st.IsCompleted, st.Position))
                    .ToList(),
                s.Comments.Count(c => !c.IsDeleted),
                s.Attachments.Count(a => !a.IsDeleted),
                s.TimeEntries.Where(te => !te.IsDeleted).Sum(te => te.DurationSeconds),
                s.CreatedAt));
    }
}
