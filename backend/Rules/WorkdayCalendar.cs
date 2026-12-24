namespace Backend.Rules;

/// <summary>นับวันทำการ (จันทร์–ศุกร์ ที่ไม่ใช่วันหยุดบริษัท) ทุกกฎในระบบใช้ตัวนี้ตัวเดียว</summary>
public sealed class WorkdayCalendar(IReadOnlySet<DateOnly>? holidays = null)
{
    public bool IsWorkday(DateOnly d) =>
        d.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday) && holidays?.Contains(d) != true;

    /// <summary>วันทำการลำดับที่ n นับจาก d ถ้า d เป็นวันทำการ d คือลำดับที่ 1</summary>
    public DateOnly NthWorkday(DateOnly d, int n)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(n, 1);
        while (!IsWorkday(d)) d = d.AddDays(1);
        for (var i = 1; i < n; i++) d = NextWorkday(d);
        return d;
    }

    public DateOnly NextWorkday(DateOnly d)
    {
        do d = d.AddDays(1); while (!IsWorkday(d));
        return d;
    }

    /// <summary>ถอยหลัง n วันทำการ ไม่นับ d</summary>
    public DateOnly WorkdaysBefore(DateOnly d, int n)
    {
        for (var i = 0; i < n; i++) do d = d.AddDays(-1); while (!IsWorkday(d));
        return d;
    }

    /// <summary>จำนวนวันทำการตั้งแต่ from ถึงก่อน toExclusive</summary>
    public int CountWorkdays(DateOnly from, DateOnly toExclusive)
    {
        var n = 0;
        for (var d = from; d < toExclusive; d = d.AddDays(1)) if (IsWorkday(d)) n++;
        return n;
    }

    /// <summary>ถ้าตรงวันหยุด ถอยกลับไปวันทำการก่อนหน้า</summary>
    public DateOnly OnOrBefore(DateOnly d)
    {
        while (!IsWorkday(d)) d = d.AddDays(-1);
        return d;
    }
}
