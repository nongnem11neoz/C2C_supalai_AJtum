namespace Backend.Rules;

public enum Cadence { Weekly, Biweekly }
public sealed record PeriodPlan(int No, DateOnly StartsOn, DateOnly DueOn, Cadence Cadence);

/// <summary>แบ่งช่วงทดลองงานเป็นรอบฟีดแบ็ก: 4 รอบแรกรอบละ 5 วันทำการ หลังจากนั้นรอบละ 10 วันทำการ</summary>
public sealed class ProbationPlanner(WorkdayCalendar cal, int probationDays = 119)
{
    private const int WeeklyRounds = 4, MinimumWorkdays = 5;

    /// <summary>วันเริ่มงานคือวันที่ 1</summary>
    public static int DayNo(DateOnly startDate, DateOnly today) => today.DayNumber - startDate.DayNumber + 1;

    public DateOnly LastWorkday(DateOnly startDate) => cal.OnOrBefore(startDate.AddDays(probationDays - 1));

    public List<PeriodPlan> Periods(DateOnly startDate)
    {
        var last = LastWorkday(startDate);
        var periods = new List<PeriodPlan>();
        var from = cal.NthWorkday(startDate, 1);
        while (from <= last)
        {
            var cadence = periods.Count < WeeklyRounds ? Cadence.Weekly : Cadence.Biweekly;
            var due = cal.NthWorkday(from, cadence == Cadence.Weekly ? 5 : 10);
            if (due > last) due = last;

            // เศษท้ายที่สั้นกว่า 1 สัปดาห์ ให้รวมกับรอบก่อนหน้า จะได้ไม่ต้องให้ฟีดแบ็กถี่เกินไป
            if (cal.CountWorkdays(from, due.AddDays(1)) < MinimumWorkdays && periods.Count > 0)
                periods[^1] = periods[^1] with { DueOn = due };
            else
                periods.Add(new PeriodPlan(periods.Count + 1, from, due, cadence));

            from = cal.NextWorkday(due);
        }
        return periods;
    }

    /// <summary>วันนัดคุยสำคัญ ถ้าตรงวันหยุดให้เลื่อนมาวันทำการก่อนหน้า</summary>
    public DateOnly MilestoneDate(DateOnly startDate, int dayNo) => cal.OnOrBefore(startDate.AddDays(dayNo - 1));
}
