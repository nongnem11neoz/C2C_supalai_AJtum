using Backend.Common;
using Backend.Data;
using Backend.Data.Seed;
using Backend.Models;
using Backend.Rules;
using Backend.Services.Alerts;
using Backend.Services.NewHires;
using Microsoft.EntityFrameworkCore;

namespace Backend.Services.Demo;

/// <summary>เครื่องมือเดโม: เลื่อนวันของระบบ, เตรียมของให้เสร็จ และกลับไปข้อมูลตั้งต้น ใช้ได้เฉพาะโหมดเดโม</summary>
public sealed class DemoService(AppDbContext db, DemoClock clock, NewHireFactory factory, CurrentUser current, IAlertEvaluator alerts)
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

    /// <summary>ทำงานของฝ่ายและเอกสารให้เสร็จทั้งหมด ไม่แตะงานของหัวหน้า เพราะเรื่องที่เราเล่าคือมีคนรอต้อนรับไหม</summary>
    public async Task FinishPreparationAsync(Guid newHireId)
    {
        var newHire = await db.NewHires.Include(n => n.ChecklistItems).Include(n => n.Documents)
            .FirstOrDefaultAsync(n => n.Id == newHireId) ?? throw AppErrors.NotFound();
        var today = clock.Today;

        foreach (var doc in newHire.Documents.Where(d => d.SubmittedOn is null)) doc.SubmittedOn = today;
        foreach (var item in newHire.ChecklistItems.Where(i => i.OwnerType == OwnerType.Department && i.Status != ItemStatus.Done))
        {
            item.Status = ItemStatus.Done;
            item.StartedOn ??= today;
            item.DoneOn = today;
            item.DoneById = current.Id;
        }
        await db.SaveChangesAsync();
    }

    public async Task ResetAsync()
    {
        await DemoSeeder.ResetAsync(db, factory);
        clock.Forget();
        await EvaluateAllAlertsAsync();
    }

    private async Task EvaluateAllAlertsAsync()
    {
        var ids = await db.NewHires.AsNoTracking().Select(n => n.Id).ToListAsync();
        foreach (var id in ids) await alerts.EvaluateAsync(id);
    }
}
