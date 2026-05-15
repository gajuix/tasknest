using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskNest.Application.DTOs.List;
using TaskNest.Application.Lists;
using TaskNest.Core.Interfaces;

namespace TaskNest.Api.Controllers;

[ApiController]
[Route("api/lists")]
[Authorize]
public class ListController : ControllerBase
{
    private readonly IListService _listService;
    private readonly ICurrentUser _currentUser;

    public ListController(IListService listService, ICurrentUser currentUser)
    {
        _listService = listService;
        _currentUser = currentUser;
    }

    /// <summary>Board'a yeni kolon ekler; Position = mevcut max + 100.</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateListDto dto, CancellationToken ct)
    {
        var result = await _listService.CreateAsync(_currentUser.UserId, dto, ct);
        return StatusCode(201, result);
    }

    /// <summary>Kolon adını, rengini veya WIP limitini günceller.</summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateListDto dto, CancellationToken ct)
    {
        var result = await _listService.UpdateAsync(_currentUser.UserId, id, dto, ct);
        return Ok(result);
    }

    /// <summary>Kolonu siler. Açık görev varsa 422; ?force=true ile task'ları da siler.</summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id, [FromQuery] bool force = false, CancellationToken ct = default)
    {
        await _listService.DeleteAsync(_currentUser.UserId, id, force, ct);
        return NoContent();
    }

    /// <summary>Tek kolon pozisyon güncellemesi; PositionCalculator ortalama algoritması.</summary>
    [HttpPatch("{id}/position")]
    public async Task<IActionResult> UpdatePosition(Guid id, [FromBody] ListPositionDto dto, CancellationToken ct)
    {
        var result = await _listService.UpdatePositionAsync(_currentUser.UserId, id, dto, ct);
        return Ok(result);
    }

    /// <summary>Bulk reorder: tüm kolonlar 100, 200, 300... olarak yeniden numaralandırılır.</summary>
    [HttpPost("reorder")]
    public async Task<IActionResult> Reorder([FromBody] ReorderListsDto dto, CancellationToken ct)
    {
        await _listService.ReorderAsync(_currentUser.UserId, dto, ct);
        return NoContent();
    }
}
