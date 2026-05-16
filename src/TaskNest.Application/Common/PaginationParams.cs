namespace TaskNest.Application.Common;

/// <summary>Sayfalama parametreleri. Controller'dan binding ile doldurulur.</summary>
public record PaginationParams(int Page = 1, int PageSize = 20);
