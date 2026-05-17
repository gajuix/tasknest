namespace TaskNest.Application.DTOs.Task;

/// <summary>
/// Task taşıma isteği.
/// afterTaskId veya beforeTaskId'den sadece biri verilebilir.
/// İkisi de null ise: listenin sonuna taşır.
/// </summary>
public record MoveTaskDto(
    Guid TargetListId,
    Guid? AfterTaskId = null,
    Guid? BeforeTaskId = null);
