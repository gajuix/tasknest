using FluentValidation;
using TaskNest.Application.DTOs.Workspace;

namespace TaskNest.Application.Validators.Workspace;

public class UpdateWorkspaceValidator : AbstractValidator<UpdateWorkspaceDto>
{
    public UpdateWorkspaceValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.Name).NotEmpty().Length(2, 100);
        RuleFor(x => x.Description).MaximumLength(1000).When(x => x.Description is not null);
        RuleFor(x => x.Color)
            .NotEmpty()
            .Matches(@"^#[0-9A-Fa-f]{6}$")
                .WithMessage("Geçerli bir hex renk kodu giriniz (örn. #7C3AED).");
    }
}
