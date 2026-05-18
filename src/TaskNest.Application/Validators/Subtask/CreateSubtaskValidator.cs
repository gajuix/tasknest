using FluentValidation;
using TaskNest.Application.DTOs.Subtask;

namespace TaskNest.Application.Validators.Subtask;

public class CreateSubtaskValidator : AbstractValidator<CreateSubtaskDto>
{
    public CreateSubtaskValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;
        RuleFor(x => x.TaskItemId).NotEqual(Guid.Empty);
        RuleFor(x => x.Title).NotEmpty().MaximumLength(300);
    }
}
