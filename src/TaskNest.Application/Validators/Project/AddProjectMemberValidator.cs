using FluentValidation;
using TaskNest.Application.DTOs.Project;
using TaskNest.Core.Constants;

namespace TaskNest.Application.Validators.Project;

public class AddProjectMemberValidator : AbstractValidator<AddProjectMemberDto>
{
    private static readonly string[] ValidRoles = [MembershipRoles.Admin, MembershipRoles.Member, MembershipRoles.Viewer];

    public AddProjectMemberValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.UserId).NotEqual(Guid.Empty);
        RuleFor(x => x.Role)
            .NotEmpty()
            .Must(r => ValidRoles.Contains(r))
                .WithMessage($"Rol şunlardan biri olmalıdır: {string.Join(", ", ValidRoles)}");
    }
}
