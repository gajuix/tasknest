using FluentValidation;
using TaskNest.Application.Auth.DTOs;

namespace TaskNest.Application.Auth.Validators;

public class RegisterTenantValidator : AbstractValidator<RegisterTenantDto>
{
    public RegisterTenantValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.CompanyName)
            .NotEmpty()
            .Length(2, 200);

        RuleFor(x => x.Slug)
            .NotEmpty()
            .Length(3, 50)
            .Matches(@"^[a-z0-9]+(?:-[a-z0-9]+)*$")
                .WithMessage("Slug yalnızca küçük harf, rakam ve tire içerebilir.");

        RuleFor(x => x.OwnerEmail)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(200);

        RuleFor(x => x.OwnerPassword)
            .NotEmpty()
            .Length(8, 100)
            .Matches(@"[A-Z]").WithMessage("Parola en az bir büyük harf içermelidir.")
            .Matches(@"[a-z]").WithMessage("Parola en az bir küçük harf içermelidir.")
            .Matches(@"\d").WithMessage("Parola en az bir rakam içermelidir.");

        RuleFor(x => x.OwnerFirstName)
            .NotEmpty()
            .Length(2, 100);

        RuleFor(x => x.OwnerLastName)
            .NotEmpty()
            .Length(2, 100);
    }
}
