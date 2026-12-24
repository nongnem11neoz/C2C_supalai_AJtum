using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Backend.Common;

/// <summary>error ที่ใช้หลายฟีเจอร์ error ของฟีเจอร์ไหนให้เขียนไว้ใน Service ของฟีเจอร์นั้น</summary>
public static class AppErrors
{
    /// <summary>ไม่มีสิทธิ์ดูคนนี้ ตอบ 404 เพื่อไม่บอกว่ามีคนนี้อยู่</summary>
    public static AppException NotFound() => new(StatusCodes.Status404NotFound, "NOT_FOUND", "ไม่พบข้อมูลนี้");

    /// <summary>
    /// กันกดพร้อมกันด้วย unique index ของ PostgreSQL แล้วแปลง error รหัส 23505 เป็นคำตอบ 409
    /// เช็กด้วย if ก่อนบันทึกอย่างเดียวกันไม่ได้ เพราะ 2 request อาจผ่าน if พร้อมกัน
    /// </summary>
    public static bool IsUniqueViolation(DbUpdateException e) =>
        e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };
}

/// <summary>ใช้ได้เฉพาะเมื่อ Demo:Enabled เป็น true ไม่งั้นตอบ 404 เหมือนไม่มีเส้นทางนี้</summary>
public sealed class DemoOnlyAttribute : ActionFilterAttribute
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        var config = context.HttpContext.RequestServices.GetRequiredService<IConfiguration>();
        if (!config.GetValue<bool>("Demo:Enabled")) context.Result = new NotFoundResult();
    }
}
