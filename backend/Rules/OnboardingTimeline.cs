namespace Backend.Rules;

/// <summary>พนักงานใหม่อยู่ตรงไหนของ 119 วัน คิดจากวันที่อย่างเดียว ไม่เกี่ยวกับคะแนนหรือภารกิจ</summary>
public static class OnboardingTimeline
{
    public const int ProbationDays = 119, FirstMonthWorkdays = 20;

    /// <summary>
    /// แถบ 5 ขั้น (SPEC ข้อ 8.9): 1 ก่อนวันเริ่มงาน, 2 วันเริ่มงาน, 3 หลังวันแรกถึง WD 20,
    /// 4 หลัง WD 20 ถึงวันที่ 119, 5 หลังวันที่ 119 (ใช้คำว่า "ครบ" ไม่ใช่ "ผ่าน")
    /// </summary>
    public static int Stage(WorkdayCalendar cal, DateOnly startDate, DateOnly today)
    {
        if (today < startDate) return 1;
        if (today == startDate) return 2;
        if (today <= cal.NthWorkday(startDate, FirstMonthWorkdays)) return 3;
        return ProbationPlanner.DayNo(startDate, today) <= ProbationDays ? 4 : 5;
    }

    /// <summary>
    /// รอบปัจจุบัน คือรอบล่าสุดที่เริ่มแล้ว วันหยุดท้ายรอบจึงนับเป็นรอบเดิม
    /// ก่อนวันเริ่มงานให้ถือว่ารอบ 1 คือรอบที่กำลังจะถึง
    /// </summary>
    public static int CurrentPeriodNo(IEnumerable<(int No, DateOnly StartsOn)> periods, DateOnly today) =>
        periods.Where(p => p.StartsOn <= today).Select(p => p.No).DefaultIfEmpty(1).Max();

    /// <summary>งานที่ยังไม่เริ่ม และเลยวันที่ควรเริ่มแล้ว (วันที่ควรเริ่มตรงกับวันนี้ยังไม่ถือว่าเลย)</summary>
    public static bool IsLate(DateOnly startBy, ItemStatus status, DateOnly today) =>
        status == ItemStatus.Todo && startBy < today;
}
