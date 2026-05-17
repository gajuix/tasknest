namespace TaskNest.Application.DTOs.Task;

/// <summary>Mevcut etiketlerin tamamını yenisiyle değiştirir (full replace).</summary>
public record UpdateTaskLabelsDto(IReadOnlyList<Guid> LabelIds);
