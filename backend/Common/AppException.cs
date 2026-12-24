using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Common;

/// <summary>เรื่องที่ผู้ใช้ทำไม่ได้ตามกฎ เช่น ไม่มีตั๋ว โยนตัวนี้จาก Service แล้วระบบแปลงเป็นคำตอบให้เอง</summary>
public sealed class AppException(int status, string code, string message) : Exception(message)
{
    public int Status => status;
    public string Code => code;

    /// <summary>ข้อผิดพลาดรายช่อง ใช้เมื่อข้อมูลผ่านการตรวจรูปแบบแล้ว แต่ไม่ตรงกับข้อมูลในระบบ เช่น หาหัวหน้าไม่เจอ</summary>
    public IDictionary<string, string[]>? Errors { get; init; }

    public static AppException Field(string field, string message) =>
        new(StatusCodes.Status400BadRequest, "VALIDATION", "ข้อมูลไม่ถูกต้อง") { Errors = new Dictionary<string, string[]> { [field] = [message] } };
}

public sealed class AppExceptionHandler(IProblemDetailsService problems) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception exception, CancellationToken ct)
    {
        if (exception is not AppException app) return false;
        http.Response.StatusCode = app.Status;
        var details = new ProblemDetails
        {
            Status = app.Status,
            Title = app.Message,
            Extensions = { ["code"] = app.Code },
        };
        if (app.Errors is not null) details.Extensions["errors"] = app.Errors;
        return await problems.TryWriteAsync(new ProblemDetailsContext { HttpContext = http, ProblemDetails = details });
    }
}
