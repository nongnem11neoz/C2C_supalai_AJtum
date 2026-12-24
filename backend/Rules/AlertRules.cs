namespace Backend.Rules;

public static class AlertRules
{
    /// <summary>
    /// รอบล่าสุดที่เลยกำหนดมาถึงวันทำการถัดไปแล้วแต่ยังไม่มีฟีดแบ็ก ไม่มีให้คืน null
    /// รอบเดือนแรกยาว 7 วัน หลังจากนั้น 14 วัน จึงเท่ากับเตือนเมื่อเงียบเกิน 7 หรือ 14 วัน
    /// </summary>
    public static PeriodPlan? OverduePeriod(WorkdayCalendar cal, DateOnly today, IEnumerable<PeriodPlan> periods, IReadOnlySet<int> hasFeedback)
    {
        var latestEnded = periods.Where(p => cal.NextWorkday(p.DueOn) <= today).MaxBy(p => p.No);
        return latestEnded is null || hasFeedback.Contains(latestEnded.No) ? null : latestEnded;
    }

    /// <summary>ยังไม่มี Buddy และเหลือไม่เกิน 3 วันทำการก่อนเริ่มงาน หรือเริ่มงานไปแล้ว</summary>
    public static bool NeedsBuddy(WorkdayCalendar cal, DateOnly today, DateOnly startDate, bool hasBuddy, int withinWorkdays = 3) =>
        !hasBuddy && cal.CountWorkdays(today, startDate) <= withinWorkdays;
}
