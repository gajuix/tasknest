using FluentValidation;
using TaskNest.Application.DTOs.Workspace;
using TaskNest.Core.Constants;

namespace TaskNest.Application.Validators.Workspace;

public class UpdateMemberRoleValidator : AbstractValidator<UpdateMemberRoleDto>
{
    private static readonly string[] ValidRoles = [MembershipRoles.Admin, MembershipRoles.Member, MembershipRoles.Viewer];

    public UpdateMemberRoleValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.Role)
            .NotEmpty()
            .Must(r => ValidRoles.Contains(r))
                .WithMessage($"Rol şunlardan biri olmalıdır: {string.Join(", ", ValidRoles)}");
    }
}
