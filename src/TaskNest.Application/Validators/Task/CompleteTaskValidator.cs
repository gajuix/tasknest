using FluentValidation;
using TaskNest.Application.DTOs.Task;

namespace TaskNest.Application.Validators.Task;

public class CompleteTaskValidator : AbstractValidator<CompleteTaskDto>
{
    public CompleteTaskValidator()
    {
        // isCompleted bool — FluentValidation'ın bool için özel bir kuralı yok,
        // sadece mesajın döndüğünden emin olmak için minimal validator
    }
}
