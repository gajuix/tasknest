namespace TaskNest.Application.Common;

/// <summary>Sayfalanmış API yanıtları için generic wrapper.</summary>
public record PagedResultDto<T>(
    IReadOnlyList<T> Items,
    int TotalCount,
    int Page,
    int PageSize,
    int TotalPages);
