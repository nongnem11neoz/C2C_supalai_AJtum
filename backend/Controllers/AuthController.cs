using Backend.Common;
using Backend.DTOs.Auth;
using Backend.Services.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[ApiController]
[Route("api")]
public sealed class AuthController(AuthService auth) : ControllerBase
{
    [HttpGet("auth/mock-users")]
    [AllowAnonymous, DemoOnly]
    public Task<List<MockUserGroup>> MockUsers() => auth.MockUsersAsync();

    [HttpPost("auth/mock-login")]
    [AllowAnonymous, DemoOnly]
    public async Task<IActionResult> MockLogin(MockLoginRequest request)
    {
        await auth.LoginAsync(request.UserId);
        return NoContent();
    }

    [HttpPost("auth/logout")]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        await auth.LogoutAsync();
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    public Task<MeResponse> Me() => auth.MeAsync();
}
