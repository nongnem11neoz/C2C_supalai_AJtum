namespace Backend.Rules;

public enum ItemStatus { Todo, InProgress, Done }
public enum SlotState { Ready, AtRisk, Blocked }

/// <summary>งานเตรียมรับพนักงานใหม่ 1 งาน เท่าที่การจำลองต้องใช้</summary>
public sealed record SimItem(string Code, int TypicalDays)
{
    public ItemStatus Status { get; init; } = ItemStatus.Todo;
    public DateOnly? StartedOn { get; init; }
    public string[] DependsOn { get; init; } = [];
    /// <summary>เอกสารที่ต้องได้จากพนักงานใหม่ก่อนเริ่มทำ และยังไม่ได้รับ (ได้แล้วให้เป็น null)</summary>
    public string? MissingDocument { get; init; }
    public int WorkaroundDays { get; init; } = 1;
    public bool WorkaroundRequested { get; init; }
    public bool WorkaroundDone { get; init; }
    public bool IsReady => Status == ItemStatus.Done || WorkaroundDone;
}

public sealed record SimSlot(TimeOnly StartTime, int Minutes, string Title, string[] Needs);

/// <summary>ต้นเหตุที่ทำให้ติด DocumentCode มีค่าเมื่อสาเหตุคือยังไม่ได้เอกสาร</summary>
public sealed record RootCause(string ItemCode, string? DocumentCode);
public sealed record SlotResult(SimSlot Slot, SlotState State, string[] Pending, RootCause[] Causes);
public sealed record DayOneResult(IReadOnlyList<SlotResult> Slots)
{
    public int BlockedSlots => Slots.Count(s => s.State == SlotState.Blocked);
    public int AtRiskSlots => Slots.Count(s => s.State == SlotState.AtRisk);
    public int WaitingMinutes => Slots.Where(s => s.State == SlotState.Blocked).Sum(s => s.Slot.Minutes);
}

/// <summary>
/// จำลองวันแรกจากสถานะงาน ณ วันนี้ โดยสมมติว่างานที่ค้างอยู่เริ่มทำวันนี้ทุกงาน
/// ช่วงไหนต้องใช้งานที่เสร็จไม่ทันก่อนวันเริ่มงาน ช่วงนั้นถือว่า "ติด"
/// </summary>
public sealed class DayOneSimulator(WorkdayCalendar cal, DateOnly today, IEnumerable<SimItem> items, int documentWaitDays = 2)
{
    private readonly Dictionary<string, SimItem> _items = items.ToDictionary(i => i.Code);

    public DayOneResult Run(DateOnly startDate, IEnumerable<SimSlot> slots) =>
        new(slots.Select(slot => Evaluate(slot, startDate)).ToList());

    /// <summary>วันเริ่มงานเร็วที่สุดที่ไม่มีช่วงไหนติด ถ้าไม่ใช้ทางแก้เพิ่ม</summary>
    public DateOnly EarliestClearDate(DateOnly startDate, IReadOnlyList<SimSlot> slots)
    {
        while (Run(startDate, slots).BlockedSlots > 0) startDate = cal.NextWorkday(startDate);
        return startDate;
    }

    private SlotResult Evaluate(SimSlot slot, DateOnly startDate)
    {
        var pending = slot.Needs.Select(code => _items[code]).Where(i => !i.IsReady).ToList();
        var late = pending.Where(i => ExpectedFinish(i) >= startDate).ToList();
        var state = late.Count > 0 ? SlotState.Blocked : pending.Count > 0 ? SlotState.AtRisk : SlotState.Ready;
        return new SlotResult(slot, state, [.. pending.Select(i => i.Code)], [.. late.Select(FindRootCause).Distinct()]);
    }

    /// <summary>วันที่คาดว่างานจะเสร็จ (เสร็จภายในสิ้นวันนั้น)</summary>
    private DateOnly ExpectedFinish(SimItem item)
    {
        if (item.WorkaroundRequested) return cal.NthWorkday(today, item.WorkaroundDays);
        if (item.Status == ItemStatus.InProgress)
        {
            var planned = cal.NthWorkday(item.StartedOn ?? today, item.TypicalDays);
            return planned > today ? planned : cal.NthWorkday(today, 1);
        }
        var waits = WaitingFor(item);
        var begin = waits.Count == 0 ? cal.NthWorkday(today, 1) : cal.NextWorkday(waits.Max(w => w.Until));
        return cal.NthWorkday(begin, item.TypicalDays);
    }

    private sealed record Wait(DateOnly Until, SimItem? Item, string? Document);

    /// <summary>สิ่งที่ต้องได้ก่อนเริ่มงานนี้: เอกสารที่ยังไม่ได้ และงานก่อนหน้าที่ยังไม่เสร็จ</summary>
    private List<Wait> WaitingFor(SimItem item)
    {
        var waits = item.DependsOn.Select(code => _items[code]).Where(i => !i.IsReady)
            .Select(i => new Wait(ExpectedFinish(i), i, null)).ToList();
        if (item.MissingDocument is not null)
            waits.Add(new Wait(cal.NthWorkday(today, documentWaitDays), null, item.MissingDocument));
        return waits;
    }

    /// <summary>ไล่ตามสิ่งที่ทำให้รอนานที่สุดไปเรื่อยๆ จนเจอตัวที่ไม่ได้รอใครแล้ว</summary>
    private RootCause FindRootCause(SimItem item)
    {
        var alreadyMoving = item.WorkaroundRequested || item.Status == ItemStatus.InProgress;
        var longest = alreadyMoving ? null : WaitingFor(item).MaxBy(w => w.Until);
        if (longest is null) return new RootCause(item.Code, null);
        return longest.Item is null ? new RootCause(item.Code, longest.Document) : FindRootCause(longest.Item);
    }
}
