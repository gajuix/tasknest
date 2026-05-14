using FluentValidation;
using TaskNest.Application.Auth.DTOs;

namespace TaskNest.Application.Auth.Validators;

public class RefreshTokenValidator : AbstractValidator<RefreshTokenDto>
{
    public RefreshTokenValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.RefreshToken)
            .NotEmpty()
            .MaximumLength(100);
    }
}
