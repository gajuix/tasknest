using FluentValidation;
using TaskNest.Application.DTOs.Task;

namespace TaskNest.Application.Validators.Task;

public class UpdateTaskLabelsValidator : AbstractValidator<UpdateTaskLabelsDto>
{
    public UpdateTaskLabelsValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.LabelIds).NotNull();
        RuleForEach(x => x.LabelIds)
            .NotEqual(Guid.Empty)
            .WithMessage("Etiket ID'lerinden biri geçersiz.");
    }
}
