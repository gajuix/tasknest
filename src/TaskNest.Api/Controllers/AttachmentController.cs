using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskNest.Application.Attachments;
using TaskNest.Application.Common.DTOs;
using TaskNest.Core.Interfaces;

namespace TaskNest.Api.Controllers;

[ApiController]
[Route("api/attachments")]
[Authorize]
public class AttachmentController : ControllerBase
{
    private readonly IAttachmentService _attachmentService;
    private readonly ICurrentUser _currentUser;

    public AttachmentController(IAttachmentService attachmentService, ICurrentUser currentUser)
    {
        _attachmentService = attachmentService;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Göreve dosya ekler.
    /// Form: taskItemId (Guid) + file (IFormFile).
    /// Max 25 MB. İzin verilen tipler: jpg, png, gif, webp, pdf, docx, xlsx, txt, zip.
    /// </summary>
    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(26_214_400)] // 25 MB + overhead
    public async Task<IActionResult> Upload(
        [FromForm] Guid taskItemId,
        IFormFile file,
        CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new ErrorResponseDto("INVALID_FILE", "Dosya boş olamaz.", null,
                HttpContext.TraceIdentifier));

        var result = await _attachmentService.UploadAsync(_currentUser.UserId, taskItemId, file, ct);
        return StatusCode(201, result);
    }

    /// <summary>Download URL'ini yeniler (1 saat geçerli SAS URL).</summary>
    [HttpGet("{id}/download-url")]
    public async Task<IActionResult> GetDownloadUrl(Guid id, CancellationToken ct)
    {
        var url = await _attachmentService.GetDownloadUrlAsync(_currentUser.UserId, id, ct);
        return Ok(new { Url = url, ExpiresAt = DateTime.UtcNow.AddHours(1) });
    }

    /// <summary>Eki siler (metadata soft-delete; blob 30 gün retain edilir).</summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _attachmentService.DeleteAsync(_currentUser.UserId, id, ct);
        return NoContent();
    }
}
