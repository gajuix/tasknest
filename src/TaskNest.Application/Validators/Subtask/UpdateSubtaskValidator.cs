using FluentValidation;
using TaskNest.Application.DTOs.Subtask;

namespace TaskNest.Application.Validators.Subtask;

public class UpdateSubtaskValidator : AbstractValidator<UpdateSubtaskDto>
{
    public UpdateSubtaskValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;
        RuleFor(x => x.Title).NotEmpty().MaximumLength(300);
    }
}
