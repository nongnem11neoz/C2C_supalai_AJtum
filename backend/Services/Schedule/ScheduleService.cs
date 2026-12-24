using Backend.Common;
using Backend.Data;
using Backend.DTOs.Schedule;
using Backend.Models;
using Backend.Rules;
using Backend.Services.NewHires;
using Backend.Services.People;
using Microsoft.EntityFrameworkCore;

namespace Backend.Services.Schedule;

/// <summary>
/// ตารางเดือนแรก (F3) ใช้ ScheduleItem ที่สร้างไว้ตอนรับพนักงานใหม่ ไม่คิดวันที่ใหม่
/// จัดกลุ่มที่นี่ตาม SPEC ข้อ 8.4 หน้าเว็บแค่แสดงตามที่ได้
/// </summary>
public sealed class ScheduleService(AppDbContext db, NewHireAccess access, IClock clock, WorkdayCalendar cal)
{
    private const int FirstMonth = OnboardingTimeline.FirstMonthWorkdays, DaysPerWeek = 5, DailyUntil = 5;

    public async Task<ScheduleResponse> MineAsync()
    {
        var n = await access.MineAsync(q => q.AsNoTracking().Include(x => x.ScheduleItems).Include(x => x.Periods).ThenInclude(p => p.Feedback));
        var today = clock.Today;
        var finished = IsFinished(n.StartDate, today);
        var items = n.ScheduleItems.OrderBy(s => s.Date).ThenBy(s => s.StartTime).ToList();
        ScheduleItemView View(ScheduleItem s) => ToView(s, today, finished);

        var groups = new List<ScheduleGroup>();
        void Add(string kind, int? weekNo, int fromWd, int toWd)
        {
            var from = cal.NthWorkday(n.StartDate, fromWd);
            var to = cal.NthWorkday(n.StartDate, toWd);
            groups.Add(new ScheduleGroup(kind, weekNo, from, to, from <= today && today <= to,
                items.Where(s => s.WorkdayNo >= fromWd && s.WorkdayNo <= toWd).Select(View).ToList()));
        }
        Add("first_day", null, 1, 1);
        for (var wd = 2; wd <= DailyUntil; wd++) Add("day", null, wd, wd);
        for (int fromWd = DailyUntil + 1, week = 2; fromWd <= FirstMonth; fromWd += DaysPerWeek, week++)
            Add("week", week, fromWd, Math.Min(fromWd + DaysPerWeek - 1, FirstMonth));

        ScheduleSummary? summary = null;
        if (finished)
        {
            var lastDay = cal.NthWorkday(n.StartDate, FirstMonth);
            summary = new ScheduleSummary(
                items.Count(s => s.DoneOn is not null), items.Count,
                n.Periods.Count(p => p.DueOn <= lastDay && p.Feedback is not null),
                await KnownPeopleReader.ReadAsync(db, n.Id));
        }

        var next = items.FirstOrDefault(s => s.Date > today);
        return new ScheduleResponse(today, n.StartDate, finished, groups,
            items.Where(s => s.Date == today).Select(View).ToList(),
            next is null ? null : View(next), summary);
    }

    /// <summary>
    /// ติ๊กหรือเอาออก ของคนอื่นตอบ 404 เพื่อไม่บอกว่ามีรายการนั้นอยู่ ติ๊กซ้ำไม่เปลี่ยนวันที่ติ๊กครั้งแรก
    /// ติ๊กได้เฉพาะรายการที่ถึงวันแล้ว และตารางยังไม่จบ
    /// </summary>
    public async Task<ScheduleItemView> TickAsync(Guid itemId, bool done)
    {
        var mine = await access.MineAsync(q => q.AsNoTracking());
        var item = await db.ScheduleItems.FirstOrDefaultAsync(s => s.Id == itemId && s.NewHireId == mine.Id)
            ?? throw AppErrors.NotFound();
        var today = clock.Today;
        if (IsFinished(mine.StartDate, today))
            throw new AppException(StatusCodes.Status409Conflict, "SCHEDULE_CLOSED", "ตารางเดือนแรกจบแล้ว");
        if (item.Date > today)
            throw new AppException(StatusCodes.Status409Conflict, "SCHEDULE_NOT_DUE", "ยังไม่ถึงวันของรายการนี้");

        if (!done) item.DoneOn = null;
        else item.DoneOn ??= today;
        await db.SaveChangesAsync();
        return ToView(item, today, finished: false);
    }

    /// <summary>วันนี้เลยวันที่ของ WD 20 แล้ว ตรงกับแถบ 5 ขั้นที่ขึ้นขั้น 4</summary>
    private bool IsFinished(DateOnly start, DateOnly today) => OnboardingTimeline.Stage(cal, start, today) >= 4;

    private static ScheduleItemView ToView(ScheduleItem s, DateOnly today, bool finished) =>
        new(s.Id, s.Date, s.StartTime, s.StartTime.AddMinutes(s.Minutes), s.Title, s.Place, s.DoneOn is not null,
            !finished && s.Date <= today);
}
