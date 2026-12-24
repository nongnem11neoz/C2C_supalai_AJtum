using System.Security.Claims;
using Backend.Models;

namespace Backend.Common;

/// <summary>
/// ชื่อบทบาทที่ใช้ใน [Authorize(Roles = ...)] ตรงกับค่าที่ API ส่งออก
/// ตอนนี้ล็อกอินจำลอง ต่อ SSO ทีหลังแค่ให้ SSO ใส่ claim ชุดเดียวกัน ส่วนอื่นไม่ต้องแก้
/// </summary>
public static class Roles
{
    public const string Hr = "hr";
    public const string Manager = "manager";
    public const string Department = "department";
    public const string NewHire = "new_hire";
    public const string HrOrManager = "hr,manager";

    public static string Of(UserRole role) => role switch
    {
        UserRole.Hr => Hr,
        UserRole.Manager => Manager,
        UserRole.Department => Department,
        UserRole.NewHire => NewHire,
        _ => "employee",
    };
}

public static class AppClaims
{
    public const string DepartmentCode = "department_code";
}

/// <summary>ผู้ใช้ที่ล็อกอินอยู่ใน request นี้ ส่วนอื่นของระบบรู้จักแค่ตัวนี้ ไม่ต้องรู้ว่าล็อกอินด้วยวิธีไหน</summary>
public sealed class CurrentUser(IHttpContextAccessor accessor)
{
    private ClaimsPrincipal? Principal => accessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public Guid Id => Guid.TryParse(Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
        ? id
        : throw new AppException(StatusCodes.Status401Unauthorized, "NOT_LOGGED_IN", "กรุณาเข้าสู่ระบบ");

    public string Role => Principal?.FindFirstValue(ClaimTypes.Role) ?? "";
    public string? DepartmentCode => Principal?.FindFirstValue(AppClaims.DepartmentCode);

    public bool IsHr => Role == Roles.Hr;
    public bool IsManager => Role == Roles.Manager;
    public bool IsDepartment => Role == Roles.Department;
    public bool IsNewHire => Role == Roles.NewHire;
}
