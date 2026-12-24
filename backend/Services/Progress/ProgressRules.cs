using Backend.Rules;

namespace Backend.Services.Progress;

/// <summary>
/// กฎของเป้าหมายและฟีดแบ็ก (SPEC ข้อ 8.5) เป็นฟังก์ชันที่ไม่ยุ่งกับฐานข้อมูล จะได้ทดสอบและอธิบายง่าย
/// อยู่ในโฟลเดอร์ของฟีเจอร์ Progress เพราะ Rules/ เป็นไฟล์ของคน A (SPEC ข้อ 5.2)
/// </summary>
public static class ProgressRules
{
    public const int MaxGoals = 3, MilestoneOpensDaysBefore = 7, Day90MissingMin = 10;

    /// <summary>ใส่หรือแก้เป้าหมายได้เฉพาะรอบปัจจุบันกับรอบถัดไป และรอบนั้นต้องยังไม่ได้ฟีดแบ็ก</summary>
    public static bool CanEditGoals(int periodNo, int currentPeriodNo, bool hasFeedback) =>
        !hasFeedback && (periodNo == currentPeriodNo || periodNo == currentPeriodNo + 1);

    /// <summary>เขียนอัปเดตและให้ฟีดแบ็กได้ตั้งแต่วันแรกของรอบ</summary>
    public static bool HasStarted(DateOnly startsOn, DateOnly today) => startsOn <= today;

    /// <summary>บันทึกนัดได้ตั้งแต่ 7 วันก่อนวันนัด เผื่อหัวหน้านัดคุยก่อนวันจริงเล็กน้อย</summary>
    public static DateOnly MilestoneOpensOn(DateOnly dueOn) => dueOn.AddDays(-MilestoneOpensDaysBefore);

    /// <summary>
    /// รอบที่ฟอร์มฟีดแบ็กเปิดให้ก่อน ใช้กฎเดียวกับแจ้งเตือน "ยังไม่ได้ให้ฟีดแบ็ก" (AlertRules.OverduePeriod)
    /// หัวหน้าเห็นแจ้งเตือนแล้วกดเข้ามาจะเจอรอบเดียวกัน ถ้าไม่มีรอบที่เลยกำหนดใช้รอบปัจจุบัน
    /// </summary>
    public static int FeedbackPeriodNo(WorkdayCalendar cal, DateOnly today, IReadOnlyList<PeriodPlan> periods,
        IReadOnlySet<int> hasFeedback, int currentPeriodNo) =>
        AlertRules.OverduePeriod(cal, today, periods, hasFeedback)?.No ?? currentPeriodNo;

    /// <summary>เลยกำหนดถึงวันทำการถัดไปแล้วยังไม่มีฟีดแบ็ก นับแบบเดียวกับแจ้งเตือน</summary>
    public static bool IsOverdue(WorkdayCalendar cal, DateOnly dueOn, DateOnly today, bool hasFeedback) =>
        !hasFeedback && cal.NextWorkday(dueOn) <= today;

    /// <summary>
    /// จะได้คุยกับหัวหน้าครั้งถัดไปวันไหน: วันที่ใกล้ที่สุดตั้งแต่วันนี้ ระหว่างวันครบกำหนดของรอบที่ยังไม่มีฟีดแบ็ก
    /// กับนัดสำคัญที่ยังไม่ได้คุย ถ้าวันเดียวกันให้นัดสำคัญมาก่อน เพราะสำคัญกว่า
    /// </summary>
    public static (string Kind, DateOnly On, int? PeriodNo)? NextTalk(DateOnly today,
        IEnumerable<(int No, DateOnly DueOn, bool HasFeedback)> periods,
        IEnumerable<(string Kind, DateOnly DueOn, bool Held)> milestones)
    {
        var candidates = milestones.Where(m => !m.Held && m.DueOn >= today)
            .Select(m => (m.Kind, On: m.DueOn, PeriodNo: (int?)null, Order: 0))
            .Concat(periods.Where(p => !p.HasFeedback && p.DueOn >= today)
                .Select(p => (Kind: "period", On: p.DueOn, PeriodNo: (int?)p.No, Order: 1)))
            .OrderBy(c => c.On).ThenBy(c => c.Order)
            .ToList();
        return candidates.Count == 0 ? null : (candidates[0].Kind, candidates[0].On, candidates[0].PeriodNo);
    }

    /// <summary>"ควรปรับ" ต้องบอกขั้นต่อไปเสมอ 10–300 ตัวอักษร ห้ามบอกว่าควรปรับโดยไม่บอกว่าต้องทำอะไร</summary>
    public static bool NextStepMissing(string? nextStep) => (nextStep?.Trim().Length ?? 0) < 10;
}
