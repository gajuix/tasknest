using FluentValidation;
using TaskNest.Application.DTOs.TimeEntry;

namespace TaskNest.Application.Validators.TimeEntry;

public class UpdateTimeEntryValidator : AbstractValidator<UpdateTimeEntryDto>
{
    public UpdateTimeEntryValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;
        RuleFor(x => x.StartedAt).NotEmpty();
        RuleFor(x => x)
            .Must(x => !x.EndedAt.HasValue || x.EndedAt.Value > x.StartedAt)
            .WithMessage("EndedAt başlangıç tarihinden önce veya eşit olamaz.")
            .When(x => x.EndedAt.HasValue);
        RuleFor(x => x.Note).MaximumLength(500).When(x => x.Note is not null);
    }
}
