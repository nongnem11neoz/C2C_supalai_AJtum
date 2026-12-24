using Backend.Common;
using Backend.Data;
using Backend.Models;
using Backend.Rules;
using Microsoft.EntityFrameworkCore;

namespace Backend.Services.Alerts;

/// <summary>
/// คิดแจ้งเตือนของพนักงานใหม่ 1 คนใหม่ตามกฎข้อ 8.7 กฎอยู่ใน Rules/AlertRules.cs ที่นี่แค่เปิด แก้ หรือปิดแถว
/// เรียกซ้ำกี่ครั้งก็ได้ผลเท่าเดิม: มีอันที่เปิดอยู่แล้วจะแก้อันเดิม ไม่สร้างเพิ่ม
/// no_one_to_ask ไม่ยุ่ง เพราะพนักงานใหม่เป็นคนเปิดและ HR เป็นคนปิด
/// </summary>
public sealed class AlertEvaluator(AppDbContext db, IClock clock, WorkdayCalendar cal) : IAlertEvaluator
{
    private sealed record Wanted(string Title, string Suggestion, int? PeriodNo);

    public async Task EvaluateAsync(Guid newHireId)
    {
        // ถ้าเรียกพร้อมกันแล้วชน unique index (อีกคนเพิ่งสร้างแถวไป) ให้อ่านใหม่แล้วแก้อันเดิมอีก 1 รอบ
        try { await EvaluateOnceAsync(newHireId); }
        catch (DbUpdateException e) when (AppErrors.IsUniqueViolation(e))
        {
            db.ChangeTracker.Clear();
            await EvaluateOnceAsync(newHireId);
        }
    }

    private async Task EvaluateOnceAsync(Guid newHireId)
    {
        var n = await db.NewHires.AsNoTracking()
            .Include(x => x.Periods).ThenInclude(p => p.Update)
            .Include(x => x.Periods).ThenInclude(p => p.Feedback)
            .FirstOrDefaultAsync(x => x.Id == newHireId);
        if (n is null) return;
        var today = clock.Today;
        // หลังวันที่ 119 ทดลองงานจบแล้ว ไม่แจ้งทั้ง 2 กฎ และปิดอันที่ค้าง
        var active = ProbationPlanner.DayNo(n.StartDate, today) <= OnboardingTimeline.ProbationDays;

        await ApplyAsync(n, AlertType.FeedbackOverdue, UserRole.Manager, active ? FeedbackWanted(n, today) : null);
        await ApplyAsync(n, AlertType.NoBuddy, UserRole.Hr, active ? NoBuddyWanted(n, today) : null);
        await db.SaveChangesAsync();
    }

    private Wanted? FeedbackWanted(NewHire n, DateOnly today)
    {
        var plans = n.Periods.Select(p => new PeriodPlan(p.No, p.StartsOn, p.DueOn, p.Cadence)).ToList();
        var hasFeedback = n.Periods.Where(p => p.Feedback is not null).Select(p => p.No).ToHashSet();
        var overdue = AlertRules.OverduePeriod(cal, today, plans, hasFeedback);
        if (overdue is null) return null;

        // เรื่องที่ติดล่าสุดจากรอบที่ยังไม่ได้ฟีดแบ็กเท่านั้น เรื่องของรอบที่หัวหน้าตอบไปแล้วถือว่าคุยกันแล้ว
        var stuck = n.Periods
            .Where(p => p.Feedback is null && p.Update?.StuckWith is { } s && !string.IsNullOrWhiteSpace(s))
            .OrderByDescending(p => p.Update!.UpdatedOn).ThenByDescending(p => p.No)
            .Select(p => p.Update!.StuckWith!.Trim())
            .FirstOrDefault();
        return new Wanted(AlertText.FeedbackTitle(n.DisplayName, overdue.StartsOn, overdue.DueOn),
            AlertText.FeedbackSuggestion(n.DisplayName, stuck), overdue.No);
    }

    private Wanted? NoBuddyWanted(NewHire n, DateOnly today)
    {
        if (!AlertRules.NeedsBuddy(cal, today, n.StartDate, n.BuddyId is not null)) return null;
        return new Wanted(AlertText.NoBuddyTitle(n.DisplayName, cal.CountWorkdays(today, n.StartDate), today >= n.StartDate),
            AlertText.NoBuddySuggestion, null);
    }

    /// <summary>ควรมีแต่ไม่มีให้สร้าง มีอยู่แล้วให้แก้ข้อความอันเดิม ไม่ควรมีแล้วให้ปิด (เก็บแถวไว้เป็นประวัติ)</summary>
    private async Task ApplyAsync(NewHire n, AlertType type, UserRole recipient, Wanted? wanted)
    {
        var open = await db.Alerts.FirstOrDefaultAsync(a => a.NewHireId == n.Id && a.Type == type && a.ResolvedOn == null);
        if (wanted is null)
        {
            if (open is not null) open.ResolvedOn = clock.Today;
            return;
        }
        if (open is null)
        {
            db.Alerts.Add(new Alert
            {
                Id = Guid.CreateVersion7(), Type = type, NewHireId = n.Id, RecipientRole = recipient,
                RecipientUserId = recipient == UserRole.Manager ? n.ManagerId : null,
                Title = wanted.Title, Suggestion = wanted.Suggestion, PeriodNo = wanted.PeriodNo, CreatedOn = clock.Today,
            });
            return;
        }
        (open.Title, open.Suggestion, open.PeriodNo) = (wanted.Title, wanted.Suggestion, wanted.PeriodNo);
    }
}
