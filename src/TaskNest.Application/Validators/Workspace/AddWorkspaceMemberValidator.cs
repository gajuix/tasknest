using FluentValidation;
using TaskNest.Application.DTOs.Workspace;
using TaskNest.Core.Constants;

namespace TaskNest.Application.Validators.Workspace;

public class AddWorkspaceMemberValidator : AbstractValidator<AddWorkspaceMemberDto>
{
    private static readonly string[] ValidRoles = [MembershipRoles.Admin, MembershipRoles.Member, MembershipRoles.Viewer];

    public AddWorkspaceMemberValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.UserId).NotEqual(Guid.Empty);
        RuleFor(x => x.Role)
            .NotEmpty()
            .Must(r => ValidRoles.Contains(r))
                .WithMessage($"Rol şunlardan biri olmalıdır: {string.Join(", ", ValidRoles)}");
    }
}
