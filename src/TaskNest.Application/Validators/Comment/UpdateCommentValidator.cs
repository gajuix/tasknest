using FluentValidation;
using TaskNest.Application.DTOs.Comment;

namespace TaskNest.Application.Validators.Comment;

public class UpdateCommentValidator : AbstractValidator<UpdateCommentDto>
{
    public UpdateCommentValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;
        RuleFor(x => x.Body).NotEmpty().MaximumLength(10000);
    }
}
