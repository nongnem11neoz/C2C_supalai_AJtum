using System.Text.Json;
using Backend.Common;
using Backend.DTOs.Missions;
using Backend.Services.Missions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

/// <summary>ภารกิจและตั๋ว (F7 ส่วนแรก) พนักงานใหม่ดูและส่งของตัวเอง HR และหัวหน้าดูสิ่งที่ส่งมาเท่าที่บทบาทนั้นเห็นได้</summary>
[ApiController]
[Route("api")]
public sealed class MissionsController(MissionService missions) : ControllerBase
{
    [HttpGet("me/missions")]
    [Authorize(Roles = Roles.NewHire)]
    public Task<MissionsResponse> Mine() => missions.MineAsync();

    /// <summary>body ต่างกันตามภารกิจ: HelloRequest, Day1ReportRequest, AskManagerRequest หรือ MeetThreeRequest</summary>
    [HttpPost("me/missions/{code}")]
    [Authorize(Roles = Roles.NewHire)]
    public Task<MissionSubmitResponse> Submit(string code, [FromBody] JsonElement body) => missions.SubmitAsync(code, body);

    /// <summary>HR ได้ HrMissionNotes หัวหน้าได้ ManagerMissionNotes ที่ไม่มีช่องรายงานวันแรกและตั๋ว</summary>
    [HttpGet("new-hires/{id:guid}/mission-notes")]
    [Authorize(Roles = Roles.HrOrManager)]
    [ProducesResponseType<HrMissionNotes>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Notes(Guid id) => Ok(await missions.NotesAsync(id));
}
