using Backend.Common;
using Backend.Data;
using Backend.DTOs.Progress;
using Backend.Models;
using Backend.Rules;
using Backend.Services.NewHires;
using Microsoft.EntityFrameworkCore;

namespace Backend.Services.Progress;

/// <summary>ความคืบหน้าของพนักงานใหม่ 1 คน ใช้ทั้งหน้าหัวหน้า หน้าพนักงานใหม่ และหน้า HR (ดูอย่างเดียว)</summary>
public sealed class ProgressQueries(AppDbContext db, NewHireAccess access, IClock clock, WorkdayCalendar cal)
{
    public async Task<ProgressResponse> GetAsync(Guid newHireId)
    {
        // การดูไม่บันทึกว่าอ่านแล้ว พนักงานใหม่ต้องเรียก feedback/read เอง ผู้ใช้อื่นเปิดดูจึงไม่นับ
        var n = await access.GetAsync(newHireId, q => q.AsNoTracking()
            .Include(x => x.Periods).ThenInclude(p => p.Goals)
            .Include(x => x.Periods).ThenInclude(p => p.Update)
            .Include(x => x.Periods).ThenInclude(p => p.Feedback)
            .Include(x => x.Milestones));
        var today = clock.Today;
        var periods = n.Periods.OrderBy(p => p.No).ToList();
        var currentNo = OnboardingTimeline.CurrentPeriodNo(periods.Select(p => (p.No, p.StartsOn)), today);
        var plans = periods.Select(p => new PeriodPlan(p.No, p.StartsOn, p.DueOn, p.Cadence)).ToList();
        var hasFeedback = periods.Where(p => p.Feedback is not null).Select(p => p.No).ToHashSet();

        var latest = periods.Where(p => p.Feedback is not null).MaxBy(p => p.No);
        var milestones = n.Milestones.OrderBy(m => m.DueOn).ToList();
        var next = ProgressRules.NextTalk(today,
            periods.Select(p => (p.No, p.DueOn, p.Feedback is not null)),
            milestones.Select(m => (KindName(m.Kind), m.DueOn, m.HeldOn is not null)));
        var dayNo = ProbationPlanner.DayNo(n.StartDate, today);

        return new ProgressResponse(
            n.Id, n.DisplayName, n.Position, today, n.StartDate,
            dayNo, Math.Clamp(OnboardingTimeline.ProbationDays - dayNo, 0, OnboardingTimeline.ProbationDays),
            OnboardingTimeline.Stage(cal, n.StartDate, today), currentNo,
            ProgressRules.FeedbackPeriodNo(cal, today, plans, hasFeedback, currentNo),
            periods[0].DueOn,
            latest is null ? null : new LatestFeedbackView(latest.Id, latest.No, latest.Feedback!.Verdict, latest.Feedback.Message,
                latest.Feedback.NextStep, latest.Feedback.GivenOn, latest.Feedback.ReadOn),
            next is { } t ? new NextTalk(t.Kind, t.On, t.PeriodNo) : null,
            periods.Select(p => ToView(p, today, currentNo)).ToList(),
            milestones.Select(m => new MilestoneView(m.Id, m.Kind, m.DueOn, ProgressRules.MilestoneOpensOn(m.DueOn),
                m.HeldOn, m.Summary, m.Missing)).ToList());
    }

    /// <summary>ตัวอย่างของตำแหน่งนั้นในรอบนั้น ไม่มีใช้แถว "*" ไม่มีทั้งคู่ได้รายการว่าง (หน้าเว็บซ่อนปุ่ม)</summary>
    public async Task<List<GoalSuggestionView>> SuggestionsAsync(string position, int periodNo)
    {
        var rows = await db.GoalSuggestions.AsNoTracking()
            .Where(s => s.PeriodNo == periodNo && (s.Position == position || s.Position == "*"))
            .OrderBy(s => s.Title)
            .ToListAsync();
        var exact = rows.Where(s => s.Position == position).ToList();
        return (exact.Count > 0 ? exact : rows).Select(s => new GoalSuggestionView(s.Id, s.Title, s.DoneWhen)).ToList();
    }

    private PeriodView ToView(CheckInPeriod p, DateOnly today, int currentNo)
    {
        var hasFeedback = p.Feedback is not null;
        return new PeriodView(
            p.Id, p.No, p.Cadence, p.StartsOn, p.DueOn,
            ProgressRules.HasStarted(p.StartsOn, today),
            ProgressRules.IsOverdue(cal, p.DueOn, today, hasFeedback),
            ProgressRules.CanEditGoals(p.No, currentNo, hasFeedback),
            p.Goals.OrderBy(g => g.CreatedOn).ThenBy(g => g.Id)
                .Select(g => new GoalView(g.Id, g.Title, g.DoneWhen, g.IsFirstTask, g.DoneOn is not null)).ToList(),
            p.Update is { } u ? new UpdateView(u.Finished, u.StuckWith, u.UpdatedOn) : null,
            p.Feedback is { } f ? new FeedbackView(f.Verdict, f.Message, f.NextStep, f.GivenOn, f.ReadOn) : null);
    }

    /// <summary>ชื่อเดียวกับที่ API ส่งออกใน MilestoneKind</summary>
    public static string KindName(MilestoneKind kind) => kind switch
    {
        MilestoneKind.Day60 => "day_60",
        MilestoneKind.Day90 => "day_90",
        _ => "final",
    };
}
