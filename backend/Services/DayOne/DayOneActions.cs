using Backend.Common;
using Backend.Data;
using Backend.Models;
using Backend.Rules;
using Backend.Services.Alerts;
using Backend.Services.NewHires;
using Microsoft.EntityFrameworkCore;

namespace Backend.Services.DayOne;

/// <summary>ทางแก้ที่ HR กดได้จากหน้าซ้อมวันแรก: ขอหรือยกเลิกทางแก้ชั่วคราว และเตือนพนักงานใหม่ให้ส่งเอกสาร</summary>
public sealed class DayOneActions(AppDbContext db, NewHireAccess access, IClock clock, IAlertEvaluator alerts)
{
    public async Task SetWorkaroundAsync(Guid taskId, bool requested)
    {
        var item = await db.ChecklistItems.FirstOrDefaultAsync(i => i.Id == taskId) ?? throw AppErrors.NotFound();
        if (item.WorkaroundName is null || item.WorkaroundDays <= 0)
            throw new AppException(StatusCodes.Status409Conflict, "NO_WORKAROUND", "งานนี้ไม่มีทางแก้ชั่วคราว");

        if (requested)
        {
            // งานเสร็จแล้วไม่ต้องใช้ทางแก้ ตอบสำเร็จแต่ไม่เปลี่ยนอะไร
            if (item.Status == ItemStatus.Done) return;
            item.WorkaroundRequestedOn ??= clock.Today;
        }
        else
        {
            // ฝ่ายจัดของชั่วคราวให้แล้ว ยกเลิกไม่ได้ เพราะของอยู่ในมือพนักงานใหม่แล้ว
            if (item.WorkaroundDoneOn is not null)
                throw new AppException(StatusCodes.Status409Conflict, "WORKAROUND_LOCKED", "จัดของชั่วคราวให้แล้ว ยกเลิกไม่ได้");
            item.WorkaroundRequestedOn = null;
        }
        await db.SaveChangesAsync();
        await alerts.EvaluateAsync(item.NewHireId);
    }

    /// <summary>เตือนซ้ำไม่ error และไม่เปลี่ยนวันที่เตือนครั้งแรก</summary>
    public async Task RemindDocumentAsync(Guid newHireId, string code)
    {
        var n = await access.GetAsync(newHireId, q => q.Include(x => x.Documents));
        var doc = n.Documents.FirstOrDefault(d => d.Code == code) ?? throw AppErrors.NotFound();
        if (doc.SubmittedOn is not null)
            throw new AppException(StatusCodes.Status409Conflict, "DOCUMENT_SUBMITTED", "พนักงานใหม่ส่งเอกสารนี้แล้ว");
        doc.RemindedOn ??= clock.Today;
        await db.SaveChangesAsync();
        await alerts.EvaluateAsync(n.Id);
    }
}
