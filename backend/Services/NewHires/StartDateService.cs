using Backend.Common;
using Backend.Data;
using Backend.Rules;
using Backend.Services.Alerts;
using Backend.Services.Checklist;
using Microsoft.EntityFrameworkCore;

namespace Backend.Services.NewHires;

/// <summary>HR เลื่อนวันเริ่มงาน ระบบคิดวันที่ทุกอย่างใหม่ โดยเนื้อหาที่กรอกไว้แล้วต้องไม่หาย</summary>
public sealed class StartDateService(AppDbContext db, NewHireAccess access, IClock clock, WorkdayCalendar cal,
    NewHireFactory factory, IChecklistSync checklistSync, IAlertEvaluator alerts)
{
    /// <summary>
    /// เลื่อนได้เฉพาะก่อนวันเริ่มงาน และวันใหม่ต้องเป็นวันทำการที่อยู่หลังวันนี้
    /// ใช้ทั้งตอนเลื่อนจริงและตอนลองวันในหน้าซ้อมวันแรก จะได้ตรวจเหมือนกันเสมอ
    /// </summary>
    public static void EnsureValid(WorkdayCalendar cal, DateOnly today, DateOnly currentStart, DateOnly newStart)
    {
        if (today >= currentStart || newStart <= today || !cal.IsWorkday(newStart))
            throw new AppException(StatusCodes.Status400BadRequest, "START_DATE_INVALID", "เลือกวันทำการที่อยู่หลังวันนี้");
    }

    public async Task ChangeAsync(Guid id, DateOnly newStart)
    {
        var newHire = await access.GetAsync(id, q => q
            .Include(n => n.ChecklistItems)
            .Include(n => n.ScheduleItems)
            .Include(n => n.Milestones)
            .Include(n => n.Periods).ThenInclude(p => p.Goals)
            .Include(n => n.Periods).ThenInclude(p => p.Update)
            .Include(n => n.Periods).ThenInclude(p => p.Feedback));
        var today = clock.Today;

        EnsureValid(cal, today, newHire.StartDate, newStart);

        db.CheckInPeriods.AddRange(factory.Reschedule(newHire, newStart));
        await db.SaveChangesAsync();
        await checklistSync.SyncAutoItemsAsync(id);
        await alerts.EvaluateAsync(id);
    }
}
