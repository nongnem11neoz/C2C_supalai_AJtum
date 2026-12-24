using Backend.Common;
using Backend.DTOs.Alerts;
using Backend.Services.Alerts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

/// <summary>แจ้งเตือน (F6) HR และหัวหน้าเห็นของตัวเอง ฝ่ายและพนักงานใหม่ได้ 403</summary>
[ApiController]
[Route("api/alerts")]
public sealed class AlertsController(AlertService alerts, CurrentUser current) : ControllerBase
{
    /// <summary>HR ได้ HrAlertView หัวหน้าได้ ManagerAlertView ที่ไม่มีช่อง privateNote เลย</summary>
    [HttpGet]
    [Authorize(Roles = Roles.HrOrManager)]
    [ProducesResponseType<List<HrAlertView>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List() =>
        current.IsHr ? Ok(await alerts.HrListAsync()) : Ok(await alerts.ManagerListAsync());

    [HttpPost("{id:guid}/resolve")]
    [Authorize(Roles = Roles.Hr)]
    public async Task<IActionResult> Resolve(Guid id, ResolveRequest request)
    {
        await alerts.ResolveAsync(id, request.Note);
        return NoContent();
    }
}
