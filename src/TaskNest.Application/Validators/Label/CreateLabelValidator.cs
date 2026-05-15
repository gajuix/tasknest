using FluentValidation;
using TaskNest.Application.DTOs.Label;

namespace TaskNest.Application.Validators.Label;

public class CreateLabelValidator : AbstractValidator<CreateLabelDto>
{
    public CreateLabelValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.ProjectId).NotEqual(Guid.Empty);
        RuleFor(x => x.Name).NotEmpty().Length(1, 50);
        RuleFor(x => x.Color)
            .NotEmpty()
            .Matches(@"^#[0-9A-Fa-f]{6}$")
                .WithMessage("Renk değeri hex formatında olmalıdır (örn. #EF4444).");
    }
}
