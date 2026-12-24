using Backend.Common;
using Backend.DTOs.Demo;
using Backend.Services.Demo;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[ApiController]
[Route("api/demo")]
[Authorize, DemoOnly]
public sealed class DemoController(DemoService demo) : ControllerBase
{
    [HttpPost("advance")]
    public async Task<IActionResult> Advance(DemoAdvanceRequest request)
    {
        await demo.AdvanceAsync(request.Date);
        return NoContent();
    }

    [HttpPost("finish-preparation")]
    public async Task<IActionResult> FinishPreparation(FinishPreparationRequest request)
    {
        await demo.FinishPreparationAsync(request.NewHireId);
        return NoContent();
    }

    [HttpPost("reset")]
    public async Task<IActionResult> Reset()
    {
        await demo.ResetAsync();
        return NoContent();
    }
}
