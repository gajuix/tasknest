namespace TaskNest.Application.Common.DTOs;

/// <summary>Tüm hata yanıtlarının standart şekli. GlobalExceptionMiddleware tarafından üretilir.</summary>
public record ErrorResponseDto(
    string ErrorCode,
    string Message,
    IReadOnlyDictionary<string, string[]>? Errors,
    string TraceId);
