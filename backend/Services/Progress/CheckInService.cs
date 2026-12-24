using Backend.Common;
using Backend.Data;
using Backend.DTOs.Progress;
using Backend.Models;
using Backend.Services.Alerts;
using Backend.Services.NewHires;
using Microsoft.EntityFrameworkCore;

namespace Backend.Services.Progress;

/// <summary>สิ่งที่เขียนในแต่ละรอบ: อัปเดตของพนักงานใหม่ ฟีดแบ็กของหัวหน้า การอ่านฟีดแบ็ก และบันทึกนัดสำคัญ</summary>
public sealed class CheckInService(AppDbContext db, NewHireAccess access, CurrentUser current, IClock clock, IAlertEvaluator alerts)
{
    private static AppException NotStarted() => new(StatusCodes.Status409Conflict, "PERIOD_NOT_STARTED", "รอบนี้ยังไม่เริ่ม");
    private static AppException Closed() => new(StatusCodes.Status409Conflict, "PERIOD_CLOSED", "แก้รอบนี้ไม่ได้แล้ว");

    /// <summary>เขียนล่วงหน้าไม่ได้ และแก้ได้จนกว่าจะได้ฟีดแบ็กของรอบนั้น</summary>
    public async Task SaveUpdateAsync(Guid periodId, UpdateRequest request)
    {
        var period = await PeriodAsync(periodId);
        var today = clock.Today;
        if (!ProgressRules.HasStarted(period.StartsOn, today)) throw NotStarted();
        if (period.Feedback is not null) throw Closed();

        // แถวใหม่ต้อง Add ตรงๆ เพราะตั้ง Id เอง ถ้าแค่ผูกกับรอบ EF จะสั่ง UPDATE
        if (period.Update is null)
        {
            period.Update = new ProgressUpdate { Id = Guid.CreateVersion7(), PeriodId = period.Id, Finished = "" };
            db.ProgressUpdates.Add(period.Update);
        }
        period.Update.Finished = request.Finished.Trim();
        period.Update.StuckWith = string.IsNullOrWhiteSpace(request.StuckWith) ? null : request.StuckWith.Trim();
        period.Update.UpdatedOn = today;
        await db.SaveChangesAsync();
        await alerts.EvaluateAsync(period.NewHireId);
    }

    /// <summary>ให้ได้ตั้งแต่วันแรกของรอบ รอบเก่าที่ยังไม่ได้ให้ ให้ย้อนหลังได้ แก้ได้จนกว่าพนักงานใหม่จะอ่าน</summary>
    public async Task SaveFeedbackAsync(Guid periodId, FeedbackRequest request)
    {
        var period = await PeriodAsync(periodId);
        var today = clock.Today;
        if (!ProgressRules.HasStarted(period.StartsOn, today)) throw NotStarted();
        if (period.Feedback?.ReadOn is not null)
            throw new AppException(StatusCodes.Status409Conflict, "FEEDBACK_LOCKED", "พนักงานใหม่อ่านแล้ว แก้ไม่ได้");

        var verdict = request.Verdict!.Value;
        if (verdict == Verdict.Adjust && ProgressRules.NextStepMissing(request.NextStep))
            throw AppException.Field("nextStep", "เลือก \"ควรปรับ\" แล้วต้องบอกขั้นต่อไปอย่างน้อย 10 ตัวอักษร");

        if (period.Feedback is null)
        {
            period.Feedback = new Feedback { Id = Guid.CreateVersion7(), PeriodId = period.Id, Message = "" };
            db.Feedbacks.Add(period.Feedback);
        }
        period.Feedback.Verdict = verdict;
        period.Feedback.Message = request.Message.Trim();
        // "ไปได้ดี" ไม่มีช่องขั้นต่อไปในหน้าเว็บ ไม่เก็บค่าเก่าที่อาจค้างจากตอนเลือก "ควรปรับ"
        period.Feedback.NextStep = verdict == Verdict.Adjust ? request.NextStep!.Trim() : null;
        period.Feedback.GivenById = current.Id;
        period.Feedback.GivenOn = today;
        await db.SaveChangesAsync();
        await alerts.EvaluateAsync(period.NewHireId);
    }

    /// <summary>
    /// พนักงานใหม่เห็นฟีดแบ็กแล้ว (หน้าแรกหรือ /me/goals) เรียกซ้ำได้ ไม่เปลี่ยนวันที่อ่านครั้งแรก
    /// ยังไม่มีฟีดแบ็กก็ตอบสำเร็จโดยไม่ทำอะไร
    /// </summary>
    public async Task MarkReadAsync(Guid periodId)
    {
        var mine = await access.MineAsync();
        var period = await db.CheckInPeriods.Include(p => p.Feedback)
            .FirstOrDefaultAsync(p => p.Id == periodId && p.NewHireId == mine.Id) ?? throw AppErrors.NotFound();
        if (period.Feedback is null || period.Feedback.ReadOn is not null) return;
        period.Feedback.ReadOn = clock.Today;
        await db.SaveChangesAsync();
    }

    /// <summary>บันทึกว่านัดคุยแล้ว ได้ตั้งแต่ 7 วันก่อนวันนัด แก้ได้ตลอด นัดวันที่ 90 ต้องบอกว่ายังขาดอะไร</summary>
    public async Task SaveMilestoneAsync(Guid milestoneId, MilestoneRequest request)
    {
        var m = await db.Milestones.FirstOrDefaultAsync(x => x.Id == milestoneId) ?? throw AppErrors.NotFound();
        await access.GetAsync(m.NewHireId);
        var today = clock.Today;
        if (today < ProgressRules.MilestoneOpensOn(m.DueOn))
            throw new AppException(StatusCodes.Status409Conflict, "MILESTONE_NOT_DUE", "ยังไม่ถึงวันนัดนี้");

        var missing = request.Missing?.Trim();
        // ให้พนักงานใหม่รู้ตัวว่ายังขาดอะไรตั้งแต่วันที่ 90 จะได้มีเวลาแก้ก่อนครบ 119 วัน
        if (m.Kind == MilestoneKind.Day90 && (missing?.Length ?? 0) < ProgressRules.Day90MissingMin)
            throw AppException.Field("missing", "นัดวันที่ 90 ต้องบอกว่ายังขาดอะไร อย่างน้อย 10 ตัวอักษร");

        m.Summary = request.Summary.Trim();
        m.Missing = string.IsNullOrEmpty(missing) ? null : missing;
        m.HeldOn ??= today;
        await db.SaveChangesAsync();
        await alerts.EvaluateAsync(m.NewHireId);
    }

    private async Task<CheckInPeriod> PeriodAsync(Guid periodId)
    {
        var period = await db.CheckInPeriods.Include(p => p.Update).Include(p => p.Feedback)
            .FirstOrDefaultAsync(p => p.Id == periodId) ?? throw AppErrors.NotFound();
        await access.GetAsync(period.NewHireId);
        return period;
    }
}
