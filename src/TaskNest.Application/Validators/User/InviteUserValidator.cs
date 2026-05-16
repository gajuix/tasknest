using FluentValidation;
using TaskNest.Application.DTOs.User;
using TaskNest.Core.Constants;

namespace TaskNest.Application.Validators.User;

public class InviteUserValidator : AbstractValidator<InviteUserDto>
{
    public InviteUserValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(200);

        RuleFor(x => x.FirstName).NotEmpty().Length(2, 100);
        RuleFor(x => x.LastName).NotEmpty().Length(2, 100);

        // Owner rolü davet ile atanamaz — sadece Admin/Member
        RuleFor(x => x.TenantRole)
            .NotEmpty()
            .Must(r => r == TenantRoles.Admin || r == TenantRoles.Member)
            .WithMessage($"Davet için geçerli roller: {TenantRoles.Admin}, {TenantRoles.Member}. Owner rolü davet ile atanamaz.");
    }
}
