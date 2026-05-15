using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskNest.Application.Boards;
using TaskNest.Application.DTOs.Board;
using TaskNest.Core.Interfaces;

namespace TaskNest.Api.Controllers;

[ApiController]
[Route("api/boards")]
[Authorize]
public class BoardController : ControllerBase
{
    private readonly IBoardService _boardService;
    private readonly ICurrentUser _currentUser;

    public BoardController(IBoardService boardService, ICurrentUser currentUser)
    {
        _boardService = boardService;
        _currentUser = currentUser;
    }

    /// <summary>Projedeki board'ları Position sırasıyla listeler.</summary>
    [HttpGet("by-project/{projectId}")]
    public async Task<IActionResult> GetByProject(Guid projectId, CancellationToken ct)
    {
        var result = await _boardService.GetByProjectAsync(_currentUser.UserId, projectId, ct);
        return Ok(result);
    }

    /// <summary>Kanban rendering için board'u listler ve task'larıyla döner.</summary>
    [HttpGet("{id}/full")]
    public async Task<IActionResult> GetFull(Guid id, CancellationToken ct)
    {
        var result = await _boardService.GetFullAsync(_currentUser.UserId, id, ct);
        return Ok(result);
    }

    /// <summary>Yeni board oluşturur; 3 default liste (To Do / In Progress / Done) otomatik eklenir.</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateBoardDto dto, CancellationToken ct)
    {
        var result = await _boardService.CreateAsync(_currentUser.UserId, dto, ct);
        return StatusCode(201, result);
    }

    /// <summary>Board adını/açıklamasını günceller.</summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateBoardDto dto, CancellationToken ct)
    {
        var result = await _boardService.UpdateAsync(_currentUser.UserId, id, dto, ct);
        return Ok(result);
    }

    /// <summary>Board'u ve içindeki listeleri/task'ları cascade soft-delete ile siler.</summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _boardService.DeleteAsync(_currentUser.UserId, id, ct);
        return NoContent();
    }

    /// <summary>Board sıralamasını değiştirir (proje içinde position update).</summary>
    [HttpPatch("{id}/position")]
    public async Task<IActionResult> UpdatePosition(Guid id, [FromBody] BoardPositionDto dto, CancellationToken ct)
    {
        var result = await _boardService.UpdatePositionAsync(_currentUser.UserId, id, dto, ct);
        return Ok(result);
    }
}
