using Backend.Common;
using Backend.Data;
using Backend.DTOs.Progress;
using Backend.Models;
using Backend.Rules;
using Backend.Services.Alerts;
using Backend.Services.Checklist;
using Backend.Services.NewHires;
using Microsoft.EntityFrameworkCore;

namespace Backend.Services.Progress;

/// <summary>เป้าหมายของแต่ละรอบ หัวหน้าเพิ่ม แก้ ลบ ส่วนติ๊กเสร็จทำได้ทั้งหัวหน้าและพนักงานใหม่</summary>
public sealed class GoalService(AppDbContext db, NewHireAccess access, IClock clock, IChecklistSync checklist, IAlertEvaluator alerts)
{
    public async Task<Guid> AddAsync(Guid periodId, GoalRequest request)
    {
        var period = await PeriodAsync(periodId);
        await EnsureCanEditAsync(period);
        if (period.Goals.Count >= ProgressRules.MaxGoals)
            throw new AppException(StatusCodes.Status409Conflict, "GOAL_LIMIT", "ใส่เป้าหมายได้ไม่เกิน 3 ข้อต่อรอบ");

        var goal = new Goal
        {
            Id = Guid.CreateVersion7(), PeriodId = period.Id, Title = request.Title.Trim(), DoneWhen = request.DoneWhen.Trim(),
            CreatedOn = clock.Today,
        };
        // ตั้ง Id เองแล้วใส่ใน collection เฉยๆ EF จะเข้าใจว่าเป็นแถวเดิมและสั่ง UPDATE จึงต้อง Add ตรงๆ
        db.Goals.Add(goal);
        SetFirstTask(period, goal, request.IsFirstTask);
        await SaveAsync(period.NewHireId);
        return goal.Id;
    }

    public async Task UpdateAsync(Guid goalId, GoalRequest request)
    {
        var (period, goal) = await GoalAsync(goalId);
        await EnsureCanEditAsync(period);
        goal.Title = request.Title.Trim();
        goal.DoneWhen = request.DoneWhen.Trim();
        SetFirstTask(period, goal, request.IsFirstTask);
        await SaveAsync(period.NewHireId);
    }

    public async Task DeleteAsync(Guid goalId)
    {
        var (period, goal) = await GoalAsync(goalId);
        await EnsureCanEditAsync(period);
        db.Goals.Remove(goal);
        await SaveAsync(period.NewHireId);
    }

    /// <summary>ติ๊กเสร็จได้ตลอด ไม่ว่ารอบไหน เพราะเป็นแค่การจดว่าทำเสร็จแล้ว ไม่ใช่การเปลี่ยนเป้าหมาย</summary>
    public async Task SetDoneAsync(Guid goalId, bool done)
    {
        var (_, goal) = await GoalAsync(goalId);
        goal.DoneOn = done ? goal.DoneOn ?? clock.Today : null;
        await db.SaveChangesAsync();
    }

    /// <summary>งานชิ้นแรกมีได้ข้อเดียว เฉพาะรอบ 1 ติ๊กข้อใหม่แล้วข้อเดิมไม่เป็นงานชิ้นแรกอีก</summary>
    private static void SetFirstTask(CheckInPeriod period, Goal goal, bool isFirstTask)
    {
        if (isFirstTask && period.No != 1)
            throw AppException.Field("isFirstTask", "ใช้เป็นงานชิ้นแรกได้เฉพาะเป้าหมายรอบที่ 1");
        if (isFirstTask)
            foreach (var other in period.Goals.Where(g => g.Id != goal.Id)) other.IsFirstTask = false;
        goal.IsFirstTask = isFirstTask;
    }

    private async Task EnsureCanEditAsync(CheckInPeriod period)
    {
        var starts = await db.CheckInPeriods.AsNoTracking().Where(p => p.NewHireId == period.NewHireId)
            .Select(p => new { p.No, p.StartsOn }).ToListAsync();
        var currentNo = OnboardingTimeline.CurrentPeriodNo(starts.Select(p => (p.No, p.StartsOn)), clock.Today);
        if (!ProgressRules.CanEditGoals(period.No, currentNo, period.Feedback is not null))
            throw new AppException(StatusCodes.Status409Conflict, "PERIOD_CLOSED", "แก้รอบนี้ไม่ได้แล้ว");
    }

    /// <summary>บันทึกแล้วให้งานของหัวหน้า first_goal กับ first_task ตรงกับเป้าหมายจริง และคิดแจ้งเตือนใหม่</summary>
    private async Task SaveAsync(Guid newHireId)
    {
        await db.SaveChangesAsync();
        await checklist.SyncAutoItemsAsync(newHireId);
        await alerts.EvaluateAsync(newHireId);
    }

    /// <summary>รอบที่ผู้ใช้คนนี้มีสิทธิ์ดู ไม่มีสิทธิ์ตอบ 404</summary>
    private async Task<CheckInPeriod> PeriodAsync(Guid periodId)
    {
        var period = await db.CheckInPeriods.Include(p => p.Goals).Include(p => p.Feedback)
            .FirstOrDefaultAsync(p => p.Id == periodId) ?? throw AppErrors.NotFound();
        await access.GetAsync(period.NewHireId);
        return period;
    }

    private async Task<(CheckInPeriod, Goal)> GoalAsync(Guid goalId)
    {
        var periodId = await db.Goals.Where(g => g.Id == goalId).Select(g => (Guid?)g.PeriodId).FirstOrDefaultAsync()
            ?? throw AppErrors.NotFound();
        var period = await PeriodAsync(periodId);
        return (period, period.Goals.Single(g => g.Id == goalId));
    }
}
