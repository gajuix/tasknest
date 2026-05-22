using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskNest.Application.DTOs.Task;
using TaskNest.Application.Tasks;
using TaskNest.Core.Interfaces;

namespace TaskNest.Api.Controllers;

[ApiController]
[Route("api/tasks")]
[Authorize]
public class TaskController : ControllerBase
{
    private readonly ITaskService _taskService;
    private readonly ICurrentUser _currentUser;

    public TaskController(ITaskService taskService, ICurrentUser currentUser)
    {
        _taskService = taskService;
        _currentUser = currentUser;
    }

    /// <summary>Görevi tüm ilişkili verilerle getirir.</summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await _taskService.GetByIdAsync(_currentUser.UserId, id, ct);
        return Ok(result);
    }

    /// <summary>Yeni görev oluşturur. Proje üyesi olmalı.</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateTaskDto dto, CancellationToken ct)
    {
        var result = await _taskService.CreateAsync(_currentUser.UserId, dto, ct);
        return StatusCode(201, result);
    }

    /// <summary>Görev başlık/açıklama/öncelik/tarih günceller.</summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateTaskDto dto, CancellationToken ct)
    {
        var result = await _taskService.UpdateAsync(_currentUser.UserId, id, dto, ct);
        return Ok(result);
    }

    /// <summary>
    /// Görevi taşır (aynı board içinde liste veya pozisyon değişikliği).
    /// afterTaskId veya beforeTaskId ile komşu belirtin; ikisi de null ise sona taşır.
    /// </summary>
    [HttpPatch("{id}/move")]
    public async Task<IActionResult> Move(Guid id, [FromBody] MoveTaskDto dto, CancellationToken ct)
    {
        var result = await _taskService.MoveAsync(_currentUser.UserId, id, dto, ct);
        return Ok(result);
    }

    /// <summary>Görevi tek kullanıcıya atar (null → unassign). Backward compat.</summary>
    [HttpPatch("{id}/assign")]
    public async Task<IActionResult> Assign(Guid id, [FromBody] AssignTaskDto dto, CancellationToken ct)
    {
        var result = await _taskService.AssignAsync(_currentUser.UserId, id, dto, ct);
        return Ok(result);
    }

    /// <summary>Görevin tüm atananlarını değiştirir (boş liste = kimse atanmamış).</summary>
    [HttpPut("{id}/assignees")]
    public async Task<IActionResult> UpdateAssignees(Guid id, [FromBody] UpdateAssigneesDto dto, CancellationToken ct)
    {
        var result = await _taskService.UpdateAssigneesAsync(_currentUser.UserId, id, dto, ct);
        return Ok(result);
    }

    /// <summary>Görevi tamamlandı/açık olarak işaretler.</summary>
    [HttpPatch("{id}/complete")]
    public async Task<IActionResult> Complete(Guid id, [FromBody] CompleteTaskDto dto, CancellationToken ct)
    {
        var result = await _taskService.CompleteAsync(_currentUser.UserId, id, dto, ct);
        return Ok(result);
    }

    /// <summary>Görevin etiketlerini tamamen değiştirir (full replace).</summary>
    [HttpPatch("{id}/labels")]
    public async Task<IActionResult> UpdateLabels(Guid id, [FromBody] UpdateTaskLabelsDto dto, CancellationToken ct)
    {
        var result = await _taskService.UpdateLabelsAsync(_currentUser.UserId, id, dto, ct);
        return Ok(result);
    }

    /// <summary>Görevi siler. Proje Admin yetkisi gerektirir.</summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _taskService.DeleteAsync(_currentUser.UserId, id, ct);
        return NoContent();
    }

    /// <summary>Kullanıcıya atanmış tüm görevleri döner. status: open|completed|all</summary>
    [HttpGet("my-tasks")]
    public async Task<IActionResult> GetMyTasks(
        [FromQuery] string status = "open",
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var result = await _taskService.GetMyTasksAsync(_currentUser.UserId, status, page, pageSize, ct);
        return Ok(result);
    }

    /// <summary>Görev arama — q, projectId, assigneeUserId, priority, labelId, dueBefore, dueAfter.</summary>
    [HttpGet("search")]
    public async Task<IActionResult> Search(
        [FromQuery] string? q = null,
        [FromQuery] Guid? projectId = null,
        [FromQuery] Guid? assigneeUserId = null,
        [FromQuery] string? priority = null,
        [FromQuery] Guid? labelId = null,
        [FromQuery] DateTime? dueBefore = null,
        [FromQuery] DateTime? dueAfter = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var result = await _taskService.SearchAsync(
            _currentUser.UserId, q, projectId, assigneeUserId,
            priority, labelId, dueBefore, dueAfter, page, pageSize, ct);
        return Ok(result);
    }
}
