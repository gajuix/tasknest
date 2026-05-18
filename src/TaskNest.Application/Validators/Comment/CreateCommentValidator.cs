using FluentValidation;
using TaskNest.Application.DTOs.Comment;

namespace TaskNest.Application.Validators.Comment;

public class CreateCommentValidator : AbstractValidator<CreateCommentDto>
{
    public CreateCommentValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;
        RuleFor(x => x.TaskItemId).NotEqual(Guid.Empty);
        RuleFor(x => x.Body).NotEmpty().MaximumLength(10000);
        RuleFor(x => x.ReplyToCommentId)
            .NotEqual(Guid.Empty)
            .When(x => x.ReplyToCommentId.HasValue);
    }
}
