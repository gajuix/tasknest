using FluentValidation;
using TaskNest.Application.DTOs.Project;
using TaskNest.Core.Enums;

namespace TaskNest.Application.Validators.Project;

public class UpdateProjectValidator : AbstractValidator<UpdateProjectDto>
{
    private static readonly string[] ValidStatuses = Enum.GetNames<ProjectStatus>();

    public UpdateProjectValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.Name).NotEmpty().Length(2, 100);
        RuleFor(x => x.Description).MaximumLength(2000).When(x => x.Description is not null);
        RuleFor(x => x.Color)
            .NotEmpty()
            .Matches(@"^#[0-9A-Fa-f]{6}$")
                .WithMessage("Geçerli bir hex renk kodu giriniz.");
        RuleFor(x => x.Icon).MaximumLength(50).When(x => x.Icon is not null);
        RuleFor(x => x.Status)
            .NotEmpty()
            .Must(s => ValidStatuses.Contains(s))
                .WithMessage($"Geçerli durum değerleri: {string.Join(", ", ValidStatuses)}");

        RuleFor(x => x.EndDate)
            .GreaterThanOrEqualTo(x => x.StartDate!.Value)
                .WithMessage("Bitiş tarihi başlangıç tarihinden önce olamaz.")
            .When(x => x.StartDate.HasValue && x.EndDate.HasValue);
    }
}
