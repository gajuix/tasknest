using AutoMapper;
using FluentAssertions;
using TaskNest.Application.Auth.Mappings;
using TaskNest.Application.Mappings;

namespace TaskNest.Tests.Tasks;

/// <summary>
/// AutoMapper configuration validation testleri.
/// AssertConfigurationIsValid() tüm kayıtlı map'leri doğrular;
/// ConstructUsing eksikliği veya type map yokluğu build-time değil burada yakalanır.
/// </summary>
public class TaskMappingProfileTests
{
    private static IMapper BuildMapper()
    {
        var config = new MapperConfiguration(cfg =>
        {
            cfg.AddProfile<AuthMappingProfile>();
            cfg.AddProfile<TaskMappingProfile>();
            cfg.AddProfile<SubtaskMappingProfile>();
            cfg.AddProfile<CommentMappingProfile>();
            cfg.AddProfile<AttachmentMappingProfile>();
            cfg.AddProfile<TimeEntryMappingProfile>();
            cfg.AddProfile<LabelMappingProfile>();
            cfg.AddProfile<WorkspaceMappingProfile>();
            cfg.AddProfile<ProjectMappingProfile>();
            cfg.AddProfile<BoardMappingProfile>();
            cfg.AddProfile<ListMappingProfile>();
            cfg.AddProfile<UserMappingProfile>();
            cfg.AddProfile<ActivityLogMappingProfile>();
            cfg.AddProfile<NotificationMappingProfile>();
            cfg.AddProfile<InvitationMappingProfile>();
        });
        return config.CreateMapper();
    }

    // ─── Tüm profil konfigürasyonları geçerli mi? ──────────────────────────

    [Fact]
    public void AllMappingProfiles_ConfigurationIsValid()
    {
        // AutoMapper tüm map'leri ve nested type'ları doğrular.
        // Eksik ConstructUsing, tip uyumsuzluğu veya kayıp map → exception fırlatır.
        var act = () =>
        {
            var config = new MapperConfiguration(cfg =>
            {
                cfg.AddProfile<AuthMappingProfile>();
                cfg.AddProfile<TaskMappingProfile>();
                cfg.AddProfile<SubtaskMappingProfile>();
                cfg.AddProfile<CommentMappingProfile>();
                cfg.AddProfile<AttachmentMappingProfile>();
                cfg.AddProfile<TimeEntryMappingProfile>();
                cfg.AddProfile<LabelMappingProfile>();
                cfg.AddProfile<WorkspaceMappingProfile>();
                cfg.AddProfile<ProjectMappingProfile>();
                cfg.AddProfile<BoardMappingProfile>();
                cfg.AddProfile<ListMappingProfile>();
                cfg.AddProfile<UserMappingProfile>();
                cfg.AddProfile<ActivityLogMappingProfile>();
                cfg.AddProfile<NotificationMappingProfile>();
                cfg.AddProfile<InvitationMappingProfile>();
            });
            config.AssertConfigurationIsValid();
        };

        act.Should().NotThrow();
    }

    // ─── TaskItem → TaskDetailDto tüm nested type'lar map edilebiliyor mu? ──

    [Fact]
    public void TaskDetailDto_AllNestedTypesCanBeMapped()
    {
        var mapper = BuildMapper();
        var task = new Core.Entities.TaskItem
        {
            Id = Guid.NewGuid(),
            Title = "Test",
            Priority = Core.Enums.TaskPriority.Normal,
            Position = 100m,
            ListId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            CreatedByUserId = Guid.NewGuid(),
            ExternalUuid = Guid.NewGuid().ToString(),
            Subtasks = new List<Core.Entities.Subtask>
            {
                new() {
                    Id = Guid.NewGuid(), TaskItemId = Guid.NewGuid(),
                    Title = "Sub 1", Position = 100m, IsCompleted = false,

                }
            },
            Comments     = new List<Core.Entities.Comment>(),
            Attachments  = new List<Core.Entities.Attachment>(),
            TimeEntries  = new List<Core.Entities.TimeEntry>(),
            TaskLabels   = new List<Core.Entities.TaskLabel>(),
        };

        var act = () => mapper.Map<Application.DTOs.Task.TaskDetailDto>(task);

        act.Should().NotThrow("TaskDetailDto mapping SubtaskDto ve nested türleri içeriyor");
    }
}
