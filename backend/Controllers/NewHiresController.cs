using Backend.Common;
using Backend.DTOs.NewHires;
using Backend.Services.NewHires;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[ApiController]
[Route("api")]
public sealed class NewHiresController(InboxService inbox, NewHireQueries queries, StartDateService startDates) : ControllerBase
{
    [HttpGet("hr/inbox")]
    [Authorize(Roles = Roles.Hr)]
    public Task<List<InboxItemResponse>> Inbox() => inbox.PendingAsync();

    [HttpGet("hr/inbox/{id:guid}/preview")]
    [Authorize(Roles = Roles.Hr)]
    public Task<InboxPreviewResponse> Preview(Guid id) => inbox.PreviewAsync(id);

    [HttpPost("hr/inbox/{id:guid}/accept")]
    [Authorize(Roles = Roles.Hr)]
    public async Task<ActionResult<AcceptResponse>> Accept(Guid id)
    {
        var newHireId = await inbox.AcceptAsync(id);
        return Created($"/api/new-hires/{newHireId}", new AcceptResponse(newHireId));
    }

    [HttpGet("new-hires")]
    [Authorize(Roles = Roles.HrOrManager)]
    public Task<List<NewHireRow>> List() => queries.ListAsync();

    [HttpGet("new-hires/{id:guid}")]
    [Authorize(Roles = Roles.HrOrManager)]
    public Task<NewHireDetail> Detail(Guid id) => queries.DetailAsync(id);

    [HttpPatch("new-hires/{id:guid}/start-date")]
    [Authorize(Roles = Roles.Hr)]
    public async Task<IActionResult> ChangeStartDate(Guid id, StartDateRequest request)
    {
        await startDates.ChangeAsync(id, request.StartDate);
        return NoContent();
    }

    [HttpGet("me/home")]
    [Authorize(Roles = Roles.NewHire)]
    public Task<MeHomeResponse> MeHome() => queries.MeHomeAsync();
}
