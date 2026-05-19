using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskNest.Application.Activity;
using TaskNest.Core.Interfaces;

namespace TaskNest.Api.Controllers;

[ApiController]
[Route("api/activity")]
[Authorize]
public class ActivityController : ControllerBase
{
    private readonly IActivityService _activityService;
    private readonly ICurrentUser _currentUser;

    public ActivityController(IActivityService activityService, ICurrentUser currentUser)
    {
        _activityService = activityService;
        _currentUser = currentUser;
    }

    /// <summary>Projeye ait aktivite akışı (proje üyeleri görebilir).</summary>
    [HttpGet("by-project/{projectId}")]
    public async Task<IActionResult> GetByProject(
        Guid projectId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var result = await _activityService.GetByProjectAsync(
            _currentUser.UserId, projectId, page, pageSize, ct);
        return Ok(result);
    }

    /// <summary>Giriş yapan kullanıcının kendi aktivite geçmişi.</summary>
    [HttpGet("by-user")]
    public async Task<IActionResult> GetByUser(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var result = await _activityService.GetByUserAsync(
            _currentUser.UserId, page, pageSize, ct);
        return Ok(result);
    }
}
