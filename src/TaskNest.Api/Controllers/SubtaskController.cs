using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskNest.Application.DTOs.Subtask;
using TaskNest.Application.Subtasks;
using TaskNest.Core.Interfaces;

namespace TaskNest.Api.Controllers;

[ApiController]
[Route("api/subtasks")]
[Authorize]
public class SubtaskController : ControllerBase
{
    private readonly ISubtaskService _subtaskService;
    private readonly ICurrentUser _currentUser;

    public SubtaskController(ISubtaskService subtaskService, ICurrentUser currentUser)
    {
        _subtaskService = subtaskService;
        _currentUser = currentUser;
    }

    /// <summary>Göreve yeni alt görev ekler.</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateSubtaskDto dto, CancellationToken ct)
    {
        var result = await _subtaskService.CreateAsync(_currentUser.UserId, dto, ct);
        return StatusCode(201, result);
    }

    /// <summary>Alt görev başlığını günceller.</summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateSubtaskDto dto, CancellationToken ct)
    {
        var result = await _subtaskService.UpdateAsync(_currentUser.UserId, id, dto, ct);
        return Ok(result);
    }

    /// <summary>Alt görevi tamamlandı/açık işaretler.</summary>
    [HttpPatch("{id}/complete")]
    public async Task<IActionResult> Complete(Guid id, [FromBody] CompleteSubtaskDto dto, CancellationToken ct)
    {
        var result = await _subtaskService.CompleteAsync(_currentUser.UserId, id, dto, ct);
        return Ok(result);
    }

    /// <summary>Alt görevi siler.</summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _subtaskService.DeleteAsync(_currentUser.UserId, id, ct);
        return NoContent();
    }

    /// <summary>Alt görev sıralamasını günceller.</summary>
    [HttpPatch("{id}/position")]
    public async Task<IActionResult> UpdatePosition(Guid id, [FromBody] SubtaskPositionDto dto, CancellationToken ct)
    {
        var result = await _subtaskService.UpdatePositionAsync(_currentUser.UserId, id, dto, ct);
        return Ok(result);
    }
}
