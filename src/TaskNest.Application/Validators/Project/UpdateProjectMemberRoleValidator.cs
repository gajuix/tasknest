using FluentValidation;
using TaskNest.Application.DTOs.Project;
using TaskNest.Core.Constants;

namespace TaskNest.Application.Validators.Project;

public class UpdateProjectMemberRoleValidator : AbstractValidator<UpdateProjectMemberRoleDto>
{
    private static readonly string[] ValidRoles = [MembershipRoles.Admin, MembershipRoles.Member, MembershipRoles.Viewer];

    public UpdateProjectMemberRoleValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.Role)
            .NotEmpty()
            .Must(r => ValidRoles.Contains(r))
                .WithMessage($"Rol şunlardan biri olmalıdır: {string.Join(", ", ValidRoles)}");
    }
}
