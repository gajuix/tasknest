using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskNest.Application.Comments;
using TaskNest.Application.DTOs.Comment;
using TaskNest.Core.Interfaces;

namespace TaskNest.Api.Controllers;

[ApiController]
[Route("api/comments")]
[Authorize]
public class CommentController : ControllerBase
{
    private readonly ICommentService _commentService;
    private readonly ICurrentUser _currentUser;

    public CommentController(ICommentService commentService, ICurrentUser currentUser)
    {
        _commentService = commentService;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Görev yorumu ekler. @mention'lar çözümlenerek bildirim oluşturulur.
    /// Self-mention bildirim üretmez.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCommentDto dto, CancellationToken ct)
    {
        var result = await _commentService.CreateAsync(_currentUser.UserId, dto, ct);
        return StatusCode(201, result);
    }

    /// <summary>Görevin yorumlarını sayfalanmış döner (CreatedAt ASC).</summary>
    [HttpGet("by-task/{taskId}")]
    public async Task<IActionResult> GetByTask(
        Guid taskId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var result = await _commentService.GetByTaskAsync(_currentUser.UserId, taskId, page, pageSize, ct);
        return Ok(result);
    }

    /// <summary>Yorumu günceller. SADECE yorum sahibi yapabilir.</summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateCommentDto dto, CancellationToken ct)
    {
        var result = await _commentService.UpdateAsync(_currentUser.UserId, id, dto, ct);
        return Ok(result);
    }

    /// <summary>Yorumu siler. Yorum sahibi veya proje Admin'i yapabilir.</summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _commentService.DeleteAsync(_currentUser.UserId, id, ct);
        return NoContent();
    }
}
