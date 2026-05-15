using FluentValidation;
using TaskNest.Application.DTOs.List;

namespace TaskNest.Application.Validators.List;

public class ListPositionValidator : AbstractValidator<ListPositionDto>
{
    public ListPositionValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.AfterListId)
            .NotEqual(Guid.Empty)
            .When(x => x.AfterListId.HasValue)
            .WithMessage("AfterListId geçerli bir kimlik olmalıdır.");
    }
}
