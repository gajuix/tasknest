using FluentValidation;
using TaskNest.Application.DTOs.Board;

namespace TaskNest.Application.Validators.Board;

public class BoardPositionValidator : AbstractValidator<BoardPositionDto>
{
    public BoardPositionValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        // AfterBoardId null olabilir (başa taşıma) — null değilse geçerli Guid olmalı
        RuleFor(x => x.AfterBoardId)
            .NotEqual(Guid.Empty)
            .When(x => x.AfterBoardId.HasValue)
            .WithMessage("AfterBoardId geçerli bir kimlik olmalıdır.");
    }
}
