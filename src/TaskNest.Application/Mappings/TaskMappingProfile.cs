using AutoMapper;
using TaskNest.Application.Common;
using TaskNest.Application.DTOs.Attachment;
using TaskNest.Application.DTOs.Comment;
using TaskNest.Application.DTOs.Label;
using TaskNest.Application.DTOs.Subtask;
using TaskNest.Application.DTOs.Task;
using TaskNest.Application.DTOs.TimeEntry;
using TaskNest.Core.Entities;
using TaskItemEntity = TaskNest.Core.Entities.TaskItem;

namespace TaskNest.Application.Mappings;

public class TaskMappingProfile : Profile
{
    public TaskMappingProfile()
    {
        // Pozisyonel record → ConstructUsing zorunlu (AutoMapper v12 dersi).
        // ForAllMembers(Ignore) → AssertConfigurationIsValid ConstructUsing-handled property'leri "unmapped" saymaz.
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
                s.TaskAssignees
                    .Where(ta => !ta.IsDeleted && ta.User != null)
                    .Select(ta => new AssigneeDto(
                        ta.UserId,
                        ta.User!.FirstName,
                        ta.User!.LastName,
                        ta.User!.AvatarUrl ?? GravatarHelper.GetUrl(ta.User!.Email, 200)))
                    .ToList(),
                s.CreatedAt))
            .ForAllMembers(opt => opt.Ignore());

        // ctx.Mapper.Map<> nested profillere delege eder. ForAllMembers ile validation'ı geç.
        CreateMap<TaskItemEntity, TaskDetailDto>()
            .ConstructUsing((s, ctx) => new TaskDetailDto(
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
                s.TaskAssignees
                    .Where(ta => !ta.IsDeleted && ta.User != null)
                    .Select(ta => new AssigneeDto(
                        ta.UserId,
                        ta.User!.FirstName,
                        ta.User!.LastName,
                        ta.User!.AvatarUrl ?? GravatarHelper.GetUrl(ta.User!.Email, 200)))
                    .ToList(),
                ctx.Mapper.Map<IReadOnlyList<SubtaskDto>>(
                    s.Subtasks.Where(st => !st.IsDeleted).OrderBy(st => st.Position).ToList()),
                ctx.Mapper.Map<IReadOnlyList<CommentDto>>(
                    s.Comments.Where(c => !c.IsDeleted).OrderBy(c => c.CreatedAt).ToList()),
                ctx.Mapper.Map<IReadOnlyList<AttachmentDto>>(
                    s.Attachments.Where(a => !a.IsDeleted).OrderByDescending(a => a.CreatedAt).ToList()),
                ctx.Mapper.Map<IReadOnlyList<TimeEntryDto>>(
                    s.TimeEntries.Where(te => !te.IsDeleted).OrderByDescending(te => te.StartedAt).ToList()),
                s.TimeEntries.Where(te => !te.IsDeleted).Sum(te => te.DurationSeconds),
                s.CreatedAt))
            .ForAllMembers(opt => opt.Ignore());
    }
}
