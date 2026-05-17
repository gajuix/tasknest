using FluentValidation;
using TaskNest.Application.DTOs.Task;
using TaskNest.Core.Enums;

namespace TaskNest.Application.Validators.Task;

public class CreateTaskValidator : AbstractValidator<CreateTaskDto>
{
    private static readonly string[] ValidPriorities = Enum.GetNames<TaskPriority>();

    public CreateTaskValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.ListId).NotEqual(Guid.Empty);
        RuleFor(x => x.Title).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Description).MaximumLength(10000).When(x => x.Description is not null);
        RuleFor(x => x.Priority)
            .NotEmpty()
            .Must(p => ValidPriorities.Contains(p))
            .WithMessage($"Geçerli öncelik değerleri: {string.Join(", ", ValidPriorities)}");
        RuleFor(x => x.EstimatedMinutes).GreaterThanOrEqualTo(0);
        RuleFor(x => x.AssigneeUserId)
            .NotEqual(Guid.Empty)
            .When(x => x.AssigneeUserId.HasValue)
            .WithMessage("AssigneeUserId geçerli bir kimlik olmalıdır.");
        RuleFor(x => x.DueDate)
            .Must(d => d!.Value.Kind == DateTimeKind.Utc)
            .WithMessage("DueDate UTC formatında olmalıdır.")
            .When(x => x.DueDate.HasValue);
    }
}
