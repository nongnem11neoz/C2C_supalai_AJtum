using System.ComponentModel.DataAnnotations;
using Backend.Common;
using Backend.DTOs.Progress;
using Backend.Services.Progress;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

/// <summary>
/// เป้าหมายและฟีดแบ็ก (F4) HR ดูได้อย่างเดียว หัวหน้าดูและเขียนของลูกทีม พนักงานใหม่ดูและเขียนส่วนของตัวเอง
/// ใครเห็นคนไหนตรวจซ้ำใน Service ด้วย NewHireAccess ไม่มีสิทธิ์ตอบ 404
/// </summary>
[ApiController]
[Route("api")]
public sealed class ProgressController(ProgressQueries queries, GoalService goals, CheckInService checkIns) : ControllerBase
{
    private const string ManagerOrOwner = Roles.Manager + "," + Roles.NewHire;

    [HttpGet("new-hires/{id:guid}/progress")]
    [Authorize(Roles = Roles.HrOrManager + "," + Roles.NewHire)]
    public Task<ProgressResponse> Progress(Guid id) => queries.GetAsync(id);

    [HttpGet("goal-suggestions")]
    [Authorize(Roles = Roles.Manager)]
    public Task<List<GoalSuggestionView>> Suggestions([FromQuery, Required] string position, [FromQuery, Range(1, 99)] int periodNo) =>
        queries.SuggestionsAsync(position, periodNo);

    [HttpPost("periods/{id:guid}/goals")]
    [Authorize(Roles = Roles.Manager)]
    public async Task<IActionResult> AddGoal(Guid id, GoalRequest request)
    {
        var goalId = await goals.AddAsync(id, request);
        return Created($"/api/goals/{goalId}", new { id = goalId });
    }

    [HttpPut("goals/{id:guid}")]
    [Authorize(Roles = Roles.Manager)]
    public async Task<IActionResult> UpdateGoal(Guid id, GoalRequest request)
    {
        await goals.UpdateAsync(id, request);
        return NoContent();
    }

    [HttpDelete("goals/{id:guid}")]
    [Authorize(Roles = Roles.Manager)]
    public async Task<IActionResult> DeleteGoal(Guid id)
    {
        await goals.DeleteAsync(id);
        return NoContent();
    }

    [HttpPut("goals/{id:guid}/done")]
    [Authorize(Roles = ManagerOrOwner)]
    public async Task<IActionResult> SetGoalDone(Guid id, GoalDoneRequest request)
    {
        await goals.SetDoneAsync(id, request.Done);
        return NoContent();
    }

    [HttpPut("periods/{id:guid}/update")]
    [Authorize(Roles = Roles.NewHire)]
    public async Task<IActionResult> SaveUpdate(Guid id, UpdateRequest request)
    {
        await checkIns.SaveUpdateAsync(id, request);
        return NoContent();
    }

    [HttpPut("periods/{id:guid}/feedback")]
    [Authorize(Roles = Roles.Manager)]
    public async Task<IActionResult> SaveFeedback(Guid id, FeedbackRequest request)
    {
        await checkIns.SaveFeedbackAsync(id, request);
        return NoContent();
    }

    [HttpPost("periods/{id:guid}/feedback/read")]
    [Authorize(Roles = Roles.NewHire)]
    public async Task<IActionResult> MarkFeedbackRead(Guid id)
    {
        await checkIns.MarkReadAsync(id);
        return NoContent();
    }

    [HttpPut("milestones/{id:guid}")]
    [Authorize(Roles = Roles.Manager)]
    public async Task<IActionResult> SaveMilestone(Guid id, MilestoneRequest request)
    {
        await checkIns.SaveMilestoneAsync(id, request);
        return NoContent();
    }
}
