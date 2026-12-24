using Backend.Common;
using Backend.Data;
using Backend.Data.Seed;
using Backend.Services.Alerts;
using Microsoft.EntityFrameworkCore;

namespace Backend.Services.Demo;

/// <summary>เครื่องมือเดโม: เลื่อนวันของระบบ และกลับไปข้อมูลตั้งต้น ใช้ได้เฉพาะโหมดเดโม</summary>
public sealed class DemoService(AppDbContext db, DemoClock clock, IAlertEvaluator alerts)
{
    public async Task AdvanceAsync(DateOnly date)
    {
        // ย้อนวันไม่ได้ เพราะข้อมูลที่บันทึกไปแล้วจะมีวันที่อยู่ในอนาคต
        if (date < clock.Today)
            throw new AppException(StatusCodes.Status400BadRequest, "DEMO_BACKWARD", "เลื่อนย้อนหลังไม่ได้ ให้กดเริ่มเดโมใหม่");

        await db.SetSettingAsync(DemoClock.SettingKey, IsoDate.Format(date));
        await db.SaveChangesAsync();
        clock.Forget();
        await EvaluateAllAlertsAsync();
    }

    public async Task ResetAsync()
    {
        await DemoSeeder.ResetAsync(db);
        clock.Forget();
        await EvaluateAllAlertsAsync();
    }

    private async Task EvaluateAllAlertsAsync()
    {
        var ids = await db.NewHires.AsNoTracking().Select(n => n.Id).ToListAsync();
        foreach (var id in ids) await alerts.EvaluateAsync(id);
    }
}
