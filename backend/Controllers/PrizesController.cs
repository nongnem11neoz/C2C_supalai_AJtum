using Backend.Common;
using Backend.DTOs.Missions;
using Backend.Services.Missions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

/// <summary>วงล้อ (พนักงานใหม่) และของรางวัลกับคูปอง (HR เท่านั้น ไม่มี DELETE ของรางวัลปิดใช้ได้แต่ลบไม่ได้)</summary>
[ApiController]
[Route("api")]
public sealed class PrizesController(PrizeService wheel, PrizeAdminService admin) : ControllerBase
{
    [HttpPost("me/spin")]
    [Authorize(Roles = Roles.NewHire)]
    public Task<SpinResponse> Spin() => wheel.SpinAsync();

    [HttpGet("hr/prizes")]
    [Authorize(Roles = Roles.Hr)]
    public Task<IReadOnlyList<PrizeView>> List() => admin.ListAsync();

    [HttpPost("hr/prizes")]
    [Authorize(Roles = Roles.Hr)]
    [ProducesResponseType<PrizeView>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(PrizeCreateRequest request) => StatusCode(StatusCodes.Status201Created, await admin.CreateAsync(request));

    [HttpPut("hr/prizes/{id:guid}")]
    [Authorize(Roles = Roles.Hr)]
    public Task<PrizeView> Update(Guid id, PrizeUpdateRequest request) => admin.UpdateAsync(id, request);

    [HttpGet("hr/coupons")]
    [Authorize(Roles = Roles.Hr)]
    public Task<IReadOnlyList<HrCouponView>> Coupons() => admin.CouponsAsync();

    [HttpPost("hr/coupons/{id:guid}/redeem")]
    [Authorize(Roles = Roles.Hr)]
    public Task<HrCouponView> Redeem(Guid id) => admin.RedeemAsync(id);
}
