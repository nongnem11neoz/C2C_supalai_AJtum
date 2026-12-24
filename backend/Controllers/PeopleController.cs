using Backend.Common;
using Backend.DTOs.People;
using Backend.Services.People;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

/// <summary>
/// Buddy และเรื่องนี้ถามใคร (F5) HR และหัวหน้าเลือก Buddy ได้ (หัวหน้าเฉพาะลูกทีม คนอื่นได้ 404)
/// หน้า /me/people และปุ่ม "ไม่มีคนให้ถาม" ใช้ได้เฉพาะพนักงานใหม่ของตัวเอง
/// </summary>
[ApiController]
[Route("api")]
public sealed class PeopleController(BuddyService buddies, PeopleService people) : ControllerBase
{
    [HttpGet("new-hires/{id:guid}/buddy-candidates")]
    [Authorize(Roles = Roles.HrOrManager)]
    public Task<List<BuddyCandidate>> Candidates(Guid id) => buddies.CandidatesAsync(id);

    [HttpPut("new-hires/{id:guid}/buddy")]
    [Authorize(Roles = Roles.HrOrManager)]
    public async Task<IActionResult> SetBuddy(Guid id, BuddyRequest request)
    {
        await buddies.SetAsync(id, request.UserId!.Value);
        return NoContent();
    }

    [HttpGet("me/people")]
    [Authorize(Roles = Roles.NewHire)]
    public Task<PeopleResponse> Mine() => people.MineAsync();

    [HttpPost("me/no-one-to-ask")]
    [Authorize(Roles = Roles.NewHire)]
    public async Task<IActionResult> NoOneToAsk(NoOneToAskRequest request)
    {
        await people.NoOneToAskAsync(request.HelpTopicId!.Value, request.Note);
        return NoContent();
    }

    /// <summary>เปิดหน้า "เรื่องนี้ถามใคร" แล้วบันทึกว่าอ่านคำตอบของ HR แล้ว</summary>
    [HttpPost("me/no-one-to-ask/{id:guid}/read")]
    [Authorize(Roles = Roles.NewHire)]
    public async Task<IActionResult> MarkAnswerRead(Guid id)
    {
        await people.MarkAnswerReadAsync(id);
        return NoContent();
    }
}
