using FluentValidation;
using TaskNest.Application.Auth.DTOs;

namespace TaskNest.Application.Auth.Validators;

public class AcceptInvitationValidator : AbstractValidator<AcceptInvitationDto>
{
    public AcceptInvitationValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.Token)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.Password)
            .NotEmpty()
            .Length(8, 100)
            .Matches(@"[A-Z]").WithMessage("Parola en az bir büyük harf içermelidir.")
            .Matches(@"[a-z]").WithMessage("Parola en az bir küçük harf içermelidir.")
            .Matches(@"\d").WithMessage("Parola en az bir rakam içermelidir.");
    }
}
