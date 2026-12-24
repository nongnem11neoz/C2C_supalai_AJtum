using Backend.Common;
using Backend.DTOs.Checklist;
using Backend.Services.Checklist;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[ApiController]
[Route("api")]
public sealed class ChecklistController(ChecklistService checklist, DocumentService documents) : ControllerBase
{
    [HttpGet("new-hires/{id:guid}/tasks")]
    [Authorize(Roles = Roles.Hr)]
    public Task<List<TaskGroup>> Tasks(Guid id) => checklist.ForNewHireAsync(id);

    [HttpGet("department/tasks")]
    [Authorize(Roles = Roles.Department)]
    public Task<List<DepartmentTask>> DepartmentTasks() => checklist.ForDepartmentAsync();

    [HttpPost("tasks/{id:guid}/status")]
    [Authorize(Roles = Roles.Department + "," + Roles.Hr)]
    public async Task<IActionResult> ChangeStatus(Guid id, StatusRequest request)
    {
        await checklist.ChangeStatusAsync(id, request.Status);
        return NoContent();
    }

    [HttpPost("tasks/{id:guid}/workaround-done")]
    [Authorize(Roles = Roles.Department)]
    public async Task<IActionResult> WorkaroundDone(Guid id)
    {
        await checklist.WorkaroundDoneAsync(id);
        return NoContent();
    }

    [HttpGet("me/documents")]
    [Authorize(Roles = Roles.NewHire)]
    public Task<List<DocumentView>> MyDocuments() => documents.MineAsync();

    [HttpPut("me/documents/{code}")]
    [Authorize(Roles = Roles.NewHire)]
    public async Task<IActionResult> SetDocument(string code, DocumentRequest request)
    {
        await documents.SetAsync(code, request.Submitted);
        return NoContent();
    }
}
