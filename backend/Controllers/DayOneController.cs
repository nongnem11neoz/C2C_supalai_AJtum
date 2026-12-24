using Backend.Common;
using Backend.DTOs.DayOne;
using Backend.Services.DayOne;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

/// <summary>ซ้อมวันแรก (F2) ใช้ได้เฉพาะ HR</summary>
[ApiController]
[Route("api")]
[Authorize(Roles = Roles.Hr)]
public sealed class DayOneController(DayOneService dayOne, DayOneActions actions) : ControllerBase
{
    /// <summary>ใส่ startDate เพื่อลองวันอื่นโดยยังไม่บันทึก</summary>
    [HttpGet("new-hires/{id:guid}/day-one")]
    public Task<DayOneResponse> Simulate(Guid id, [FromQuery] DateOnly? startDate) => dayOne.SimulateAsync(id, startDate);

    [HttpPut("tasks/{id:guid}/workaround")]
    public async Task<IActionResult> SetWorkaround(Guid id, WorkaroundRequest request)
    {
        await actions.SetWorkaroundAsync(id, request.Requested);
        return NoContent();
    }

    [HttpPost("new-hires/{id:guid}/document-reminder")]
    public async Task<IActionResult> RemindDocument(Guid id, DocumentReminderRequest request)
    {
        await actions.RemindDocumentAsync(id, request.Code);
        return NoContent();
    }
}
