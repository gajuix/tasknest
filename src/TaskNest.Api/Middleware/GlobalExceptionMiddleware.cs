using System.Text.Json;
using TaskNest.Application.Common.DTOs;
using TaskNest.Core.Exceptions;

namespace TaskNest.Api.Middleware;

/// <summary>
/// Yakalanmamış exception'ları standart ErrorResponseDto formatına çevirir.
/// DomainException alt sınıfları kendi StatusCode ve ErrorCode değerlerini sağlar.
/// Beklenmedik hatalar için 500 döner, detay loglanır, istemciye sızdırılmaz.
/// </summary>
public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Core.Exceptions.ValidationException ex)
        {
            await WriteResponseAsync(context, ex.StatusCode, new ErrorResponseDto(
                ex.ErrorCode, ex.Message, ex.Errors,
                context.TraceIdentifier));
        }
        catch (DomainException ex)
        {
            _logger.LogWarning(ex, "Domain exception: {ErrorCode}", ex.ErrorCode);
            await WriteResponseAsync(context, ex.StatusCode, new ErrorResponseDto(
                ex.ErrorCode, ex.Message, null,
                context.TraceIdentifier));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Beklenmedik hata");
            await WriteResponseAsync(context, 500, new ErrorResponseDto(
                "INTERNAL_SERVER_ERROR", "Sunucu hatası. Lütfen tekrar deneyin.", null,
                context.TraceIdentifier));
        }
    }

    private static async Task WriteResponseAsync(HttpContext context, int statusCode, ErrorResponseDto body)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsync(JsonSerializer.Serialize(body, _jsonOptions));
    }
}
