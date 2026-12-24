using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Common;

/// <summary>เรื่องที่ผู้ใช้ทำไม่ได้ตามกฎ เช่น ไม่มีตั๋ว โยนตัวนี้จาก Service แล้วระบบแปลงเป็นคำตอบให้เอง</summary>
public sealed class AppException(int status, string code, string message) : Exception(message)
{
    public int Status => status;
    public string Code => code;
}

public sealed class AppExceptionHandler(IProblemDetailsService problems) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception exception, CancellationToken ct)
    {
        if (exception is not AppException app) return false;
        http.Response.StatusCode = app.Status;
        return await problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            ProblemDetails = new ProblemDetails
            {
                Status = app.Status,
                Title = app.Message,
                Extensions = { ["code"] = app.Code },
            },
        });
    }
}
