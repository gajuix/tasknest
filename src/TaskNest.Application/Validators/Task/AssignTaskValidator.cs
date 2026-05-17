using FluentValidation;
using TaskNest.Application.DTOs.Task;

namespace TaskNest.Application.Validators.Task;

public class AssignTaskValidator : AbstractValidator<AssignTaskDto>
{
    public AssignTaskValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.AssigneeUserId)
            .NotEqual(Guid.Empty)
            .When(x => x.AssigneeUserId.HasValue)
            .WithMessage("AssigneeUserId geçerli bir kimlik olmalıdır.");
    }
}
