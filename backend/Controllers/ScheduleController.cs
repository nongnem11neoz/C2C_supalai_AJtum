using Backend.Common;
using Backend.DTOs.Schedule;
using Backend.Services.Schedule;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

/// <summary>ตารางเดือนแรก (F3) ใช้ได้เฉพาะพนักงานใหม่ ดูและติ๊กได้เฉพาะของตัวเอง</summary>
[ApiController]
[Route("api/me/schedule")]
[Authorize(Roles = Roles.NewHire)]
public sealed class ScheduleController(ScheduleService schedule) : ControllerBase
{
    [HttpGet]
    public Task<ScheduleResponse> Mine() => schedule.MineAsync();

    [HttpPut("{itemId:guid}")]
    public Task<ScheduleItemView> Tick(Guid itemId, ScheduleTickRequest request) => schedule.TickAsync(itemId, request.Done!.Value);
}
