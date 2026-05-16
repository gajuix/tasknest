using FluentValidation;
using TaskNest.Application.DTOs.User;
using TaskNest.Core.Constants;

namespace TaskNest.Application.Validators.User;

public class UpdateUserValidator : AbstractValidator<UpdateUserDto>
{
    private static readonly string[] ValidRoles = [TenantRoles.Owner, TenantRoles.Admin, TenantRoles.Member];

    public UpdateUserValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.FirstName).NotEmpty().Length(2, 100);
        RuleFor(x => x.LastName).NotEmpty().Length(2, 100);
        RuleFor(x => x.TenantRole)
            .NotEmpty()
            .Must(r => ValidRoles.Contains(r))
            .WithMessage($"Geçerli roller: {string.Join(", ", ValidRoles)}");
    }
}
