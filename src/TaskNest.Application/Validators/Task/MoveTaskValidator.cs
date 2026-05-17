using FluentValidation;
using TaskNest.Application.DTOs.Task;

namespace TaskNest.Application.Validators.Task;

public class MoveTaskValidator : AbstractValidator<MoveTaskDto>
{
    public MoveTaskValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.TargetListId).NotEqual(Guid.Empty);

        // afterTaskId ve beforeTaskId aynı anda verilemez
        RuleFor(x => x)
            .Must(x => !(x.AfterTaskId.HasValue && x.BeforeTaskId.HasValue))
            .WithMessage("AfterTaskId ve BeforeTaskId aynı anda belirtilemez; yalnızca biri kullanılabilir.");

        RuleFor(x => x.AfterTaskId)
            .NotEqual(Guid.Empty)
            .When(x => x.AfterTaskId.HasValue);

        RuleFor(x => x.BeforeTaskId)
            .NotEqual(Guid.Empty)
            .When(x => x.BeforeTaskId.HasValue);
    }
}
