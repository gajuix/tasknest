using FluentValidation;
using TaskNest.Application.DTOs.List;

namespace TaskNest.Application.Validators.List;

public class CreateListValidator : AbstractValidator<CreateListDto>
{
    public CreateListValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.BoardId).NotEqual(Guid.Empty);
        RuleFor(x => x.Name).NotEmpty().Length(1, 50);
        RuleFor(x => x.Color)
            .NotEmpty()
            .Matches(@"^#[0-9A-Fa-f]{6}$")
                .WithMessage("Renk değeri hex formatında olmalıdır (örn. #94A3B8).");
        RuleFor(x => x.WipLimit)
            .GreaterThan(0)
            .When(x => x.WipLimit.HasValue)
            .WithMessage("WIP limiti 0'dan büyük olmalıdır.");
    }
}
