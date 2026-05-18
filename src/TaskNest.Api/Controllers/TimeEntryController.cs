using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskNest.Application.DTOs.TimeEntry;
using TaskNest.Application.TimeEntries;
using TaskNest.Core.Interfaces;

namespace TaskNest.Api.Controllers;

[ApiController]
[Route("api/time-entries")]
[Authorize]
public class TimeEntryController : ControllerBase
{
    private readonly ITimeEntryService _timeEntryService;
    private readonly ICurrentUser _currentUser;

    public TimeEntryController(ITimeEntryService timeEntryService, ICurrentUser currentUser)
    {
        _timeEntryService = timeEntryService;
        _currentUser = currentUser;
    }

    /// <summary>Timer başlatır. Aktif timer varsa otomatik durdurulur.</summary>
    [HttpPost("start")]
    public async Task<IActionResult> Start([FromBody] StartTimeEntryDto dto, CancellationToken ct)
    {
        var result = await _timeEntryService.StartAsync(_currentUser.UserId, dto, ct);
        return StatusCode(201, result);
    }

    /// <summary>Timer durdurur ve süreyi hesaplar.</summary>
    [HttpPost("{id}/stop")]
    public async Task<IActionResult> Stop(Guid id, CancellationToken ct)
    {
        var result = await _timeEntryService.StopAsync(_currentUser.UserId, id, ct);
        return Ok(result);
    }

    /// <summary>Aktif timer'ı döner (çalışan yoksa null).</summary>
    [HttpGet("running")]
    public async Task<IActionResult> GetRunning(CancellationToken ct)
    {
        var result = await _timeEntryService.GetRunningAsync(_currentUser.UserId, ct);
        return Ok(result);
    }

    /// <summary>Görevin zaman kayıtları ve toplam süre özeti.</summary>
    [HttpGet("by-task/{taskId}")]
    public async Task<IActionResult> GetByTask(
        Guid taskId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var result = await _timeEntryService.GetByTaskAsync(
            _currentUser.UserId, taskId, page, pageSize, ct);
        return Ok(result);
    }

    /// <summary>Zaman kaydını manuel düzenler.</summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateTimeEntryDto dto, CancellationToken ct)
    {
        var result = await _timeEntryService.UpdateAsync(_currentUser.UserId, id, dto, ct);
        return Ok(result);
    }

    /// <summary>Zaman kaydını siler (owner veya proje Admin).</summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _timeEntryService.DeleteAsync(_currentUser.UserId, id, ct);
        return NoContent();
    }
}
