using System.Security.Claims;
using Backend.Common;
using Backend.Data;
using Backend.DTOs.Auth;
using Backend.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

namespace Backend.Services.Auth;

/// <summary>
/// ล็อกอินจำลอง: เลือกผู้ใช้จากรายชื่อแล้วตั้ง cookie ของจริงต้องต่อ SSO ของบริษัท
/// ส่วนอื่นของระบบรู้จักแค่ CurrentUser จึงเปลี่ยนเป็น SSO ได้โดยแก้แค่โฟลเดอร์นี้
/// </summary>
public sealed class AuthService(AppDbContext db, CurrentUser current, IClock clock, IConfiguration config, IHttpContextAccessor http)
{
    private static readonly (UserRole Role, string Label)[] LoginRoles =
        [(UserRole.Hr, "HR"), (UserRole.Manager, "หัวหน้า"), (UserRole.Department, "ฝ่าย"), (UserRole.NewHire, "พนักงานใหม่")];

    public async Task<List<MockUserGroup>> MockUsersAsync()
    {
        // บทบาท employee (คนที่เป็น Buddy ได้) ล็อกอินไม่ได้ในรอบนี้
        var users = await db.Users.AsNoTracking().Where(u => u.Role != UserRole.Employee).OrderBy(u => u.Id).ToListAsync();
        // พนักงานใหม่ที่กรอกชื่อเล่นในภารกิจแนะนำตัว ใช้ชื่อเล่นแทนชื่อจริง (SPEC ข้อ 8.8)
        var nicknames = await db.NewHires.AsNoTracking().Where(n => n.Nickname != null)
            .ToDictionaryAsync(n => n.UserId, n => n.Nickname!);
        return LoginRoles
            .Select(r => new MockUserGroup(r.Role, r.Label,
                users.Where(u => u.Role == r.Role).Select(u =>
                {
                    var name = nicknames.GetValueOrDefault(u.Id);
                    return new MockUser(u.Id, name ?? u.Name, UserLabels.Of(u, name), u.Position);
                }).ToList()))
            .ToList();
    }

    public async Task LoginAsync(Guid userId)
    {
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId && u.Role != UserRole.Employee)
            ?? throw AppErrors.NotFound();

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Role, Roles.Of(user.Role)),
        };
        if (user.DepartmentCode is not null) claims.Add(new(AppClaims.DepartmentCode, user.DepartmentCode));

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await http.HttpContext!.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
    }

    public Task LogoutAsync() => http.HttpContext!.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

    public async Task<MeResponse> MeAsync()
    {
        // cookie อาจชี้ผู้ใช้ที่ไม่มีแล้ว ถือว่ายังไม่ได้ล็อกอิน
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == current.Id)
            ?? throw new AppException(StatusCodes.Status401Unauthorized, "NOT_LOGGED_IN", "กรุณาเข้าสู่ระบบ");

        var newHire = user.Role == UserRole.NewHire
            ? await db.NewHires.AsNoTracking().FirstOrDefaultAsync(n => n.UserId == user.Id)
            : null;

        return new MeResponse(
            user.Id,
            newHire?.DisplayName ?? user.Name,
            user.Role,
            user.DepartmentCode,
            newHire?.Id,
            clock.Today,
            config.GetValue<bool>("Demo:Enabled"),
            UserLabels.Of(user, newHire?.DisplayName),
            user.DepartmentCode is null ? null : Departments.FullNameOf(user.DepartmentCode));
    }
}
