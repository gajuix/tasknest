using FluentValidation;
using TaskNest.Application.DTOs.List;

namespace TaskNest.Application.Validators.List;

public class ReorderListsValidator : AbstractValidator<ReorderListsDto>
{
    public ReorderListsValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.BoardId).NotEqual(Guid.Empty);
        RuleFor(x => x.OrderedListIds)
            .NotEmpty()
            .WithMessage("Sıralanacak liste ID'leri boş olamaz.");
        RuleForEach(x => x.OrderedListIds)
            .NotEqual(Guid.Empty)
            .WithMessage("Liste ID'lerinden biri geçersiz (Guid.Empty).");
    }
}
