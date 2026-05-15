using FluentValidation;
using TaskNest.Application.DTOs.Board;

namespace TaskNest.Application.Validators.Board;

public class CreateBoardValidator : AbstractValidator<CreateBoardDto>
{
    public CreateBoardValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.ProjectId).NotEqual(Guid.Empty);
        RuleFor(x => x.Name).NotEmpty().Length(2, 100);
        RuleFor(x => x.Description).MaximumLength(1000).When(x => x.Description is not null);
    }
}
