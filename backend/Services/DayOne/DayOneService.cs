using Backend.Common;
using Backend.Data;
using Backend.DTOs.DayOne;
using Backend.Models;
using Backend.Rules;
using Backend.Services.NewHires;
using Microsoft.EntityFrameworkCore;

namespace Backend.Services.DayOne;

/// <summary>
/// ซ้อมวันแรก (SPEC ข้อ 8.3): แปลงงานในฐานข้อมูลเป็น SimItem แล้วให้ DayOneSimulator คิด
/// ไฟล์นี้แค่แปลงข้อมูลและเขียนข้อความ กฎการจำลองอยู่ใน Rules/DayOneSimulator.cs ที่เดียว
/// </summary>
public sealed class DayOneService(AppDbContext db, NewHireAccess access, IClock clock, WorkdayCalendar cal)
{
    private static readonly (string Code, string Label)[] PeopleTasks =
        [("buddy", "Buddy"), ("first_goal", "เป้าหมายสัปดาห์แรก"), ("first_task", "งานชิ้นแรก")];

    public async Task<DayOneResponse> SimulateAsync(Guid newHireId, DateOnly? trialStart)
    {
        var n = await access.GetAsync(newHireId, Load);
        var today = clock.Today;
        if (today >= n.StartDate) return StartedResponse(n, today);
        if (trialStart is { } trial) StartDateService.EnsureValid(cal, today, n.StartDate, trial);

        var startDate = trialStart ?? n.StartDate;
        var simulator = Simulator(n, today);
        var schedule = DayOneSchedule(n);
        var slots = schedule.Select(ToSimSlot).ToList();
        var result = simulator.Run(startDate, slots);
        var tasks = n.ChecklistItems.ToDictionary(i => i.TemplateCode);
        var workdaysLeft = cal.CountWorkdays(today, startDate);

        // งานที่วันแรกต้องใช้และยังไม่พร้อม แยกเป็น "ของ" (งานของฝ่าย) และ "คน" (งานของหัวหน้า)
        var pending = slots.SelectMany(s => s.Needs).Distinct().Select(c => tasks[c]).Where(i => !IsReady(i)).ToList();
        var causes = result.Slots
            .SelectMany(s => s.Causes)
            .GroupBy(c => c)
            .Select(g => (Task: tasks[g.Key.ItemCode], Cause: ToCause(g.Key, result.Slots.Count(s => s.Causes.Contains(g.Key)), tasks[g.Key.ItemCode], n, today, workdaysLeft)))
            // ตัวที่กระทบหลายช่วงไว้บน
            .OrderByDescending(x => x.Cause.AffectedSlots).ThenBy(x => x.Task.SortOrder)
            .Select(x => x.Cause)
            .ToList();
        var manager = await db.Users.AsNoTracking().Where(u => u.Id == n.ManagerId).Select(u => u.Name).SingleAsync();

        return new DayOneResponse(
            today, startDate, n.StartDate, trialStart is not null && trialStart != n.StartDate, false,
            n.Id, n.DisplayName, workdaysLeft,
            result.BlockedSlots, result.AtRiskSlots, result.WaitingMinutes,
            pending.Count(i => i.OwnerType == OwnerType.Department), pending.Count(i => i.OwnerType == OwnerType.Manager),
            simulator.EarliestClearDate(n.StartDate, slots),
            result.Slots.Select((s, idx) => new DayOneSlot(
                s.Slot.StartTime, s.Slot.Minutes, s.Slot.Title, schedule[idx].Place,
                s.State, s.Pending.Select(c => tasks[c].Name).ToList(), s.Causes.Select(CauseId).ToList())).ToList(),
            causes,
            ActiveWorkarounds(n),
            PeopleTasks.Select(p =>
            {
                var ready = tasks.TryGetValue(p.Code, out var t) && t.Status == ItemStatus.Done;
                return new DayOnePerson(p.Code, p.Label, ready, ready ? null : manager);
            }).ToList());
    }

    /// <summary>ผลแบบย่อของหลายคน ใช้ในตารางหน้า HR คนที่เริ่มงานแล้วไม่จำลอง</summary>
    public async Task<Dictionary<Guid, DayOneBrief?>> BriefsAsync(IReadOnlyCollection<Guid> ids)
    {
        var newHires = await Load(db.NewHires.Where(n => ids.Contains(n.Id))).ToListAsync();
        var today = clock.Today;
        var briefs = ids.Distinct().ToDictionary(id => id, _ => (DayOneBrief?)null);
        foreach (var n in newHires)
        {
            if (today >= n.StartDate)
            {
                briefs[n.Id] = new DayOneBrief(0, 0, Started: true);
                continue;
            }
            var result = Simulator(n, today).Run(n.StartDate, DayOneSchedule(n).Select(ToSimSlot).ToList());
            briefs[n.Id] = new DayOneBrief(result.BlockedSlots, result.AtRiskSlots, Started: false);
        }
        return briefs;
    }

    private static IQueryable<NewHire> Load(IQueryable<NewHire> q) => q.AsNoTracking().AsSplitQuery()
        .Include(n => n.ChecklistItems)
        .Include(n => n.Documents)
        .Include(n => n.ScheduleItems.Where(s => s.WorkdayNo == 1));

    private DayOneSimulator Simulator(NewHire n, DateOnly today)
    {
        var submitted = n.Documents.Where(d => d.SubmittedOn is not null).Select(d => d.Code).ToHashSet();
        var items = n.ChecklistItems.Select(i => new SimItem(i.TemplateCode, i.TypicalDays)
        {
            Status = i.Status,
            StartedOn = i.StartedOn,
            DependsOn = i.DependsOn,
            MissingDocument = i.RequiresDocument is { } doc && !submitted.Contains(doc) ? doc : null,
            WorkaroundDays = Math.Max(1, i.WorkaroundDays),
            WorkaroundRequested = i.WorkaroundRequestedOn is not null && i.WorkaroundDoneOn is null,
            WorkaroundDone = i.WorkaroundDoneOn is not null,
        });
        return new DayOneSimulator(cal, today, items);
    }

    /// <summary>ตารางของ WD 1 เรียงตามเวลา DayOneSimulator คืนผลตามลำดับนี้</summary>
    private static List<ScheduleItem> DayOneSchedule(NewHire n) =>
        n.ScheduleItems.Where(s => s.WorkdayNo == 1).OrderBy(s => s.StartTime).ToList();

    private static SimSlot ToSimSlot(ScheduleItem s) => new(s.StartTime, s.Minutes, s.Title, s.Needs);

    private static bool IsReady(ChecklistItem i) => i.Status == ItemStatus.Done || i.WorkaroundDoneOn is not null;

    private static string CauseId(RootCause c) => c.DocumentCode is null ? c.ItemCode : $"{c.ItemCode}:{c.DocumentCode}";

    private DayOneCause ToCause(RootCause cause, int affected, ChecklistItem task, NewHire n, DateOnly today, int workdaysLeft)
    {
        var doc = cause.DocumentCode is null ? null : n.Documents.FirstOrDefault(d => d.Code == cause.DocumentCode);
        var canRequest = task.WorkaroundName is not null && task.WorkaroundDays > 0 && task.WorkaroundRequestedOn is null;
        return new DayOneCause(
            CauseId(cause), task.Id, task.Name, affected, canRequest ? task.WorkaroundName : null,
            cause.DocumentCode, cause.DocumentCode is null ? null : DocumentCatalog.NameOf(cause.DocumentCode), doc?.RemindedOn,
            CauseText(cause, task, n, today, workdaysLeft));
    }

    /// <summary>ข้อความต้นเหตุตาม SPEC ข้อ 8.3 งานของหัวหน้าใช้คำว่า "หัวหน้า" แทนชื่อฝ่าย</summary>
    private string CauseText(RootCause cause, ChecklistItem task, NewHire n, DateOnly today, int workdaysLeft)
    {
        var owner = Departments.NameOf(task.DepartmentCode);
        if (cause.DocumentCode is { } code)
            return $"{owner}ยัง{task.Name}ไม่ได้ เพราะ{n.DisplayName}ยังไม่ได้ส่ง{DocumentCatalog.NameOf(code)}";
        // ต้นเหตุที่ไม่ได้รอใครแล้ว วันที่คาดว่าเสร็จคิดแบบเดียวกับ DayOneSimulator
        if (task.WorkaroundRequestedOn is not null && task.WorkaroundDoneOn is null)
            return $"{owner} กำลังจัดของชั่วคราวให้ คาดว่าเสร็จ{ThaiDate.Full(cal.NthWorkday(today, Math.Max(1, task.WorkaroundDays)))}";
        if (task.Status == ItemStatus.InProgress)
        {
            var planned = cal.NthWorkday(task.StartedOn ?? today, task.TypicalDays);
            return $"{owner} กำลัง{task.Name} คาดว่าเสร็จ{ThaiDate.Full(planned > today ? planned : cal.NthWorkday(today, 1))}";
        }
        return $"{owner} {task.Name}ปกติใช้ {task.TypicalDays} วันทำการ แต่เหลือ {workdaysLeft} วันทำการก่อนเริ่มงาน";
    }

    private static List<ActiveWorkaround> ActiveWorkarounds(NewHire n) => n.ChecklistItems
        // งานที่เสร็จแล้วไม่ต้องใช้ทางแก้อีก จึงไม่ต้องแสดง
        .Where(i => i.WorkaroundRequestedOn is not null && i.WorkaroundName is not null && i.Status != ItemStatus.Done)
        .OrderBy(i => i.SortOrder)
        .Select(i => new ActiveWorkaround(i.Id, i.Name, i.WorkaroundName!, Departments.NameOf(i.DepartmentCode), i.WorkaroundRequestedOn!.Value, i.WorkaroundDoneOn))
        .ToList();

    private static DayOneResponse StartedResponse(NewHire n, DateOnly today) => new(
        today, n.StartDate, n.StartDate, false, true, n.Id, n.DisplayName, 0, 0, 0, 0, 0, 0, null, [], [], [], []);
}
