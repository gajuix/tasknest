namespace TaskNest.Application.DTOs.Subtask;

/// <summary>afterSubtaskId null ise task'ın başına taşı.</summary>
public record SubtaskPositionDto(Guid? AfterSubtaskId = null);
