using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskNest.Application.DTOs.Label;
using TaskNest.Application.Labels;
using TaskNest.Core.Interfaces;

namespace TaskNest.Api.Controllers;

[ApiController]
[Route("api/labels")]
[Authorize]
public class LabelController : ControllerBase
{
    private readonly ILabelService _labelService;
    private readonly ICurrentUser _currentUser;

    public LabelController(ILabelService labelService, ICurrentUser currentUser)
    {
        _labelService = labelService;
        _currentUser = currentUser;
    }

    /// <summary>Projenin etiket listesini döner.</summary>
    [HttpGet("by-project/{projectId}")]
    public async Task<IActionResult> GetByProject(Guid projectId, CancellationToken ct)
    {
        var result = await _labelService.GetByProjectAsync(_currentUser.UserId, projectId, ct);
        return Ok(result);
    }

    /// <summary>Yeni etiket oluşturur. (ProjectId, Name) unique kısıtı uygulanır.</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateLabelDto dto, CancellationToken ct)
    {
        var result = await _labelService.CreateAsync(_currentUser.UserId, dto, ct);
        return StatusCode(201, result);
    }

    /// <summary>Etiket adını veya rengini günceller.</summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateLabelDto dto, CancellationToken ct)
    {
        var result = await _labelService.UpdateAsync(_currentUser.UserId, id, dto, ct);
        return Ok(result);
    }

    /// <summary>Etiketi siler; TaskLabel kayıtları cascade silinir.</summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _labelService.DeleteAsync(_currentUser.UserId, id, ct);
        return NoContent();
    }
}
