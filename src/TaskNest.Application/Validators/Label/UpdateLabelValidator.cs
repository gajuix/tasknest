using FluentValidation;
using TaskNest.Application.DTOs.Label;

namespace TaskNest.Application.Validators.Label;

public class UpdateLabelValidator : AbstractValidator<UpdateLabelDto>
{
    public UpdateLabelValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.Name).NotEmpty().Length(1, 50);
        RuleFor(x => x.Color)
            .NotEmpty()
            .Matches(@"^#[0-9A-Fa-f]{6}$")
                .WithMessage("Renk değeri hex formatında olmalıdır.");
    }
}
