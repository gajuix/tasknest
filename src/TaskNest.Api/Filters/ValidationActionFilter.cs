using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using TaskNest.Application.Common.DTOs;

namespace TaskNest.Api.Filters;

/// <summary>
/// FluentValidation validator'larını ASP.NET Core request pipeline'ına otomatik bağlar.
/// [FromBody] parametreleri için IValidator&lt;T&gt; varsa doğrulama çalıştırır.
/// 400 dönerken GlobalExceptionMiddleware ile uyumlu standart hata formatını kullanır.
/// </summary>
public class ValidationActionFilter : IAsyncActionFilter
{
    private readonly IServiceProvider _services;

    public ValidationActionFilter(IServiceProvider services)
    {
        _services = services;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        foreach (var (_, argument) in context.ActionArguments)
        {
            if (argument is null) continue;

            var validatorType = typeof(IValidator<>).MakeGenericType(argument.GetType());
            if (_services.GetService(validatorType) is not IValidator validator) continue;

            var validationContext = new ValidationContext<object>(argument);
            var result = await validator.ValidateAsync(validationContext, context.HttpContext.RequestAborted);

            if (!result.IsValid)
            {
                var errors = result.Errors
                    .GroupBy(e => e.PropertyName, StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(
                        g => g.Key,
                        g => g.Select(e => e.ErrorMessage).ToArray());

                var body = new ErrorResponseDto(
                    "VALIDATION_ERROR",
                    "Doğrulama hatası.",
                    errors,
                    context.HttpContext.TraceIdentifier);

                context.Result = new BadRequestObjectResult(body);
                return;
            }
        }

        await next();
    }
}
