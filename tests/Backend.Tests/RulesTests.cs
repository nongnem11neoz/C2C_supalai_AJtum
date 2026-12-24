using System.Globalization;
using Backend.Rules;
using Xunit;

namespace Backend.Tests;

// ตัวเลขทุกตัวมาจาก SPEC.md ข้อ 8 ถ้าไม่ผ่านให้แก้โค้ด ห้ามแก้ตัวเลข

internal static class Iso
{
    // ต้องระบุ InvariantCulture เพราะ Windows ที่ตั้งเป็นภาษาไทยจะอ่าน 2027 เป็น พ.ศ.
    public static DateOnly Date(string s) => DateOnly.ParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture);
    public static string Text(params IEnumerable<DateOnly> dates) =>
        string.Join(" ", dates.Select(d => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));
}

public class DayOneSimulatorTests
{
    private static readonly WorkdayCalendar Cal = new();
    private static readonly DateOnly Today = new(2027, 1, 13), Start = new(2027, 1, 18);

    private static readonly SimSlot[] Slots =
    [
        new(new(8, 30), 30, "รายงานตัว รับบัตรพนักงาน", ["card"]),
        new(new(9, 0), 90, "ปฐมนิเทศ", ["orientation"]),
        new(new(10, 30), 30, "รับโน้ตบุ๊ก", ["notebook"]),
        new(new(11, 0), 60, "เข้าอีเมลและระบบภายใน", ["email", "access"]),
        new(new(12, 0), 90, "กินข้าวกับ Buddy", ["buddy"]),
        new(new(13, 30), 90, "คุยเป้าหมายกับหัวหน้า", ["first_goal"]),
        new(new(15, 0), 120, "เริ่มงานชิ้นแรก", ["notebook", "access", "first_task"]),
    ];

    // งานของปาล์มตอนตั้งต้น ปฐมนิเทศกับที่จอดรถเสร็จแล้ว รูปถ่ายกับหน้าสมุดบัญชียังไม่ได้ส่ง
    private static Dictionary<string, SimItem> Palm() => new SimItem[]
    {
        new("email", 2),
        new("notebook", 6),
        new("access", 1) { DependsOn = ["email", "notebook"] },
        new("card", 2) { MissingDocument = "photo" },
        new("parking", 1) { Status = ItemStatus.Done },
        new("payroll", 2) { MissingDocument = "bankbook" },
        new("orientation", 1) { Status = ItemStatus.Done },
        new("buddy", 1),
        new("first_goal", 1),
        new("first_task", 1),
    }.ToDictionary(i => i.Code);

    private static DayOneResult Run(Dictionary<string, SimItem> items, DateOnly? start = null) =>
        new DayOneSimulator(Cal, Today, items.Values).Run(start ?? Start, Slots);

    private static void Expect(DayOneResult result, int blocked, int atRisk, int minutes) =>
        Assert.Equal((blocked, atRisk, minutes), (result.BlockedSlots, result.AtRiskSlots, result.WaitingMinutes));

    [Fact(DisplayName = "ตั้งต้น ติด 4 ช่วง จาก 2 ต้นเหตุ")]
    public void Baseline()
    {
        var result = Run(Palm());
        Expect(result, 4, 2, 240);
        var blockedAt = result.Slots.Where(s => s.State == SlotState.Blocked)
            .Select(s => s.Slot.StartTime.ToString("HH:mm", CultureInfo.InvariantCulture));
        Assert.Equal("08:30 10:30 11:00 15:00", string.Join(" ", blockedAt));
        var causes = result.Slots.SelectMany(s => s.Causes).ToList();
        Assert.Equal(3, causes.Count(c => c == new RootCause("notebook", null)));
        Assert.Equal(1, causes.Count(c => c == new RootCause("card", "photo")));
        Assert.Equal(4, causes.Count);
    }

    [Theory(DisplayName = "เลื่อนวันเริ่มงาน")]
    [InlineData("2027-01-20", 3, 3, 210)]
    [InlineData("2027-01-21", 2, 4, 180)]
    [InlineData("2027-01-22", 0, 6, 0)]
    public void LaterStart(string start, int blocked, int atRisk, int minutes) =>
        Expect(Run(Palm(), Iso.Date(start)), blocked, atRisk, minutes);

    [Fact(DisplayName = "วันเร็วที่สุดที่ไม่ติด คือ 22 ม.ค. 2570")]
    public void EarliestClearDate() =>
        Assert.Equal(new DateOnly(2027, 1, 22), new DayOneSimulator(Cal, Today, Palm().Values).EarliestClearDate(Start, Slots));

    [Fact(DisplayName = "แก้ทีละอย่างแล้วติดน้อยลงจนพร้อมครบ")]
    public void FixOneByOne()
    {
        var items = Palm();
        items["notebook"] = items["notebook"] with { WorkaroundRequested = true };
        Expect(Run(items), 1, 5, 30);
        items["buddy"] = items["buddy"] with { Status = ItemStatus.Done };
        Expect(Run(items), 1, 4, 30);
        items["card"] = items["card"] with { MissingDocument = null };
        Expect(Run(items), 0, 5, 0);
        foreach (var code in new[] { "email", "notebook", "access", "card", "payroll" })
            items[code] = items[code] with { Status = ItemStatus.Done, MissingDocument = null };
        Expect(Run(items), 0, 2, 0);
        items["first_goal"] = items["first_goal"] with { Status = ItemStatus.Done };
        items["first_task"] = items["first_task"] with { Status = ItemStatus.Done };
        Expect(Run(items), 0, 0, 0);
    }

    [Fact(DisplayName = "ใช้โน้ตบุ๊กสำรอง และส่งรูปถ่ายแล้ว")]
    public void LoanerAndPhoto()
    {
        var items = Palm();
        items["notebook"] = items["notebook"] with { WorkaroundRequested = true };
        items["card"] = items["card"] with { MissingDocument = null };
        Expect(Run(items), 0, 6, 0);
    }

    [Fact(DisplayName = "ใช้โน้ตบุ๊กสำรอง และออกบัตรชั่วคราวแทนรอรูปถ่าย")]
    public void TemporaryCard()
    {
        var items = Palm();
        items["notebook"] = items["notebook"] with { WorkaroundRequested = true };
        items["card"] = items["card"] with { WorkaroundRequested = true };
        Expect(Run(items), 0, 6, 0);
    }

    [Fact(DisplayName = "ส่งรูปถ่ายอย่างเดียว ยังติดเรื่องโน้ตบุ๊ก")]
    public void PhotoOnly()
    {
        var items = Palm();
        items["card"] = items["card"] with { MissingDocument = null };
        Expect(Run(items), 3, 3, 210);
    }

    [Fact(DisplayName = "เริ่มเตรียมโน้ตบุ๊กตั้งแต่ 8 ม.ค. ก็ยังเปิดสิทธิ์ไม่ทัน")]
    public void NotebookInProgress()
    {
        var items = Palm();
        items["notebook"] = items["notebook"] with { Status = ItemStatus.InProgress, StartedOn = new(2027, 1, 8) };
        Expect(Run(items), 3, 3, 210);
    }

    [Fact(DisplayName = "เมษาเริ่มงาน 1 ก.พ. ทุกงานยังไม่เริ่มแต่ยังทัน")]
    public void PlentyOfTime()
    {
        var items = Palm();
        items["orientation"] = items["orientation"] with { Status = ItemStatus.Todo };
        items["parking"] = items["parking"] with { Status = ItemStatus.Todo };
        Expect(Run(items, new(2027, 2, 1)), 0, 7, 0);
    }
}

public class ProbationAndAlertTests
{
    private static readonly WorkdayCalendar Cal = new();
    private static readonly ProbationPlanner Planner = new(Cal);
    private static readonly DateOnly Palm = new(2027, 1, 18), Nat = new(2026, 10, 16);

    [Theory(DisplayName = "รอบฟีดแบ็ก 11 รอบ")]
    [InlineData("2027-01-18", 1, "2027-01-18 2027-01-22")]
    [InlineData("2027-01-18", 4, "2027-02-08 2027-02-12")]
    [InlineData("2027-01-18", 5, "2027-02-15 2027-02-26")]
    [InlineData("2027-01-18", 8, "2027-03-29 2027-04-09")]
    [InlineData("2027-01-18", 11, "2027-05-10 2027-05-14")]
    [InlineData("2026-10-16", 1, "2026-10-16 2026-10-22")]
    [InlineData("2026-10-16", 4, "2026-11-06 2026-11-12")]
    [InlineData("2026-10-16", 5, "2026-11-13 2026-11-26")]
    [InlineData("2026-10-16", 8, "2026-12-25 2027-01-07")]
    [InlineData("2026-10-16", 11, "2027-02-05 2027-02-11")]
    public void Periods(string start, int no, string expected)
    {
        var periods = Planner.Periods(Iso.Date(start));
        Assert.Equal(11, periods.Count);
        Assert.Equal(expected, Iso.Text(periods[no - 1].StartsOn, periods[no - 1].DueOn));
    }

    [Theory(DisplayName = "นัดสำคัญวันที่ 60, 90, 112")]
    [InlineData("2027-01-18", "2027-03-18 2027-04-16 2027-05-07")]
    [InlineData("2026-10-16", "2026-12-14 2027-01-13 2027-02-04")]
    public void Milestones(string start, string expected) =>
        Assert.Equal(expected, Iso.Text(new[] { 60, 90, 112 }.Select(n => Planner.MilestoneDate(Iso.Date(start), n))));

    [Fact(DisplayName = "นับวันและวันทำการ")]
    public void DayCounting()
    {
        Assert.Equal(90, ProbationPlanner.DayNo(Nat, new(2027, 1, 13)));
        Assert.Equal("2027-01-19 2027-01-22 2027-01-25 2027-02-12", Iso.Text(new[] { 2, 5, 6, 20 }.Select(n => Cal.NthWorkday(Palm, n))));
        Assert.Equal("2027-01-15 2027-01-13 2027-01-11", Iso.Text(new[] { 1, 3, 5 }.Select(n => Cal.WorkdaysBefore(Palm, n))));
    }

    [Fact(DisplayName = "มีวันหยุดบริษัท เศษท้ายที่สั้นเกินไปต้องรวมกับรอบก่อนหน้า")]
    public void ShortTailIsMerged()
    {
        var withHolidays = new WorkdayCalendar(new HashSet<DateOnly> { new(2027, 5, 11), new(2027, 5, 12) });
        var periods = new ProbationPlanner(withHolidays).Periods(Palm);
        Assert.Equal(10, periods.Count);
        Assert.Equal("2027-04-26 2027-05-14", Iso.Text(periods[^1].StartsOn, periods[^1].DueOn));
    }

    // given = มีฟีดแบ็กแล้วตั้งแต่รอบ 1 ถึงรอบนี้, expected = รอบที่ต้องแจ้ง (0 คือไม่ต้องแจ้ง)
    [Theory(DisplayName = "ฟีดแบ็กเกินกำหนด")]
    [InlineData("2027-01-18", "2027-01-22", 0, 0)]
    [InlineData("2027-01-18", "2027-01-25", 0, 1)]
    [InlineData("2027-01-18", "2027-01-25", 1, 0)]
    [InlineData("2027-01-18", "2027-02-26", 4, 0)]
    [InlineData("2027-01-18", "2027-03-01", 4, 5)]
    [InlineData("2026-10-16", "2027-01-13", 7, 8)]
    [InlineData("2026-10-16", "2027-01-13", 8, 0)]
    [InlineData("2026-10-16", "2027-01-21", 8, 0)]
    [InlineData("2026-10-16", "2027-01-25", 8, 9)]
    public void OverdueFeedback(string start, string today, int given, int expected)
    {
        var hasFeedback = Enumerable.Range(1, given).ToHashSet();
        var overdue = AlertRules.OverduePeriod(Cal, Iso.Date(today), Planner.Periods(Iso.Date(start)), hasFeedback);
        Assert.Equal(expected, overdue?.No ?? 0);
    }

    [Theory(DisplayName = "ยังไม่มี Buddy")]
    [InlineData("2027-01-12", "2027-01-18", false, false)]
    [InlineData("2027-01-13", "2027-01-18", false, true)]
    [InlineData("2027-01-13", "2027-01-18", true, false)]
    [InlineData("2027-01-26", "2027-02-01", false, false)]
    [InlineData("2027-01-27", "2027-02-01", false, true)]
    public void NeedsBuddy(string today, string start, bool hasBuddy, bool expected) =>
        Assert.Equal(expected, AlertRules.NeedsBuddy(Cal, Iso.Date(today), Iso.Date(start), hasBuddy));
}

public class PrizeWheelTests
{
    private static readonly WheelPrize[] Prizes =
        new[] { ("กาแฟ 1 แก้ว", 10), ("คูปองข้าว 50 บาท", 8), ("สมุดโน้ต", 6), ("แก้วน้ำ", 4), ("กระเป๋าผ้า", 3) }
            .Select(p => new WheelPrize(Guid.NewGuid(), p.Item1, p.Item2)).ToArray();

    [Fact(DisplayName = "ช่องกว้างตามจำนวนที่เหลือ")]
    public void SegmentAngles() =>
        Assert.Equal("116.13 209.03 278.71 325.16 360.00",
            string.Join(" ", PrizeWheel.Segments(Prizes).Select(s => s.EndAngle.ToString("F2", CultureInfo.InvariantCulture))));

    [Theory(DisplayName = "เลขสุ่มตกช่องไหน")]
    [InlineData(0, "กาแฟ 1 แก้ว")]
    [InlineData(9, "กาแฟ 1 แก้ว")]
    [InlineData(10, "คูปองข้าว 50 บาท")]
    [InlineData(17, "คูปองข้าว 50 บาท")]
    [InlineData(18, "สมุดโน้ต")]
    [InlineData(23, "สมุดโน้ต")]
    [InlineData(24, "แก้วน้ำ")]
    [InlineData(27, "แก้วน้ำ")]
    [InlineData(28, "กระเป๋าผ้า")]
    [InlineData(30, "กระเป๋าผ้า")]
    public void Pick(int random, string expected) =>
        Assert.Equal(expected, PrizeWheel.Pick(Prizes, _ => random).Name);

    [Fact(DisplayName = "ของหมดแล้วต้องไม่ได้ของ")]
    public void NothingLeft() =>
        Assert.Throws<InvalidOperationException>(() => PrizeWheel.Pick(Prizes.Select(p => p with { Stock = 0 }), _ => 0));
}
