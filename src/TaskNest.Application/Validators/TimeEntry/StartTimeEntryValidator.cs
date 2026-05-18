using FluentValidation;
using TaskNest.Application.DTOs.TimeEntry;

namespace TaskNest.Application.Validators.TimeEntry;

public class StartTimeEntryValidator : AbstractValidator<StartTimeEntryDto>
{
    public StartTimeEntryValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;
        RuleFor(x => x.TaskItemId).NotEqual(Guid.Empty);
        RuleFor(x => x.Note).MaximumLength(500).When(x => x.Note is not null);
    }
}
