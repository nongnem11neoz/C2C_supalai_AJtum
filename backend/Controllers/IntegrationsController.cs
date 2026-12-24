using Backend.DTOs.NewHires;
using Backend.Services.NewHires;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

/// <summary>จุดที่ระบบอื่นเรียกเข้ามา ไม่ใช้ cookie ของผู้ใช้ ใช้ header X-Api-Key แทน</summary>
[ApiController]
[Route("api/integrations")]
[AllowAnonymous]
public sealed class IntegrationsController(ManpowerIntake manpower) : ControllerBase
{
    [HttpPost("manpower/new-hires")]
    [ProducesResponseType<ManpowerReceived>(StatusCodes.Status201Created)]
    [ProducesResponseType<ManpowerReceived>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ReceiveNewHire([FromHeader(Name = "X-Api-Key")] string? apiKey, ManpowerNewHireRequest request)
    {
        if (!manpower.IsValidKey(apiKey)) return Unauthorized();
        var (id, created) = await manpower.ReceiveAsync(request);
        // ส่งคนเดิมซ้ำตอบ 200 Manpower จะได้ส่งซ้ำได้อย่างปลอดภัยเมื่อไม่แน่ใจว่าครั้งก่อนถึงไหม
        return created ? StatusCode(StatusCodes.Status201Created, new ManpowerReceived(id)) : Ok(new ManpowerReceived(id));
    }
}
