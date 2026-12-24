namespace Backend.Rules;

/// <summary>งานเตรียมของ 1 งาน เท่าที่ต้องใช้ตัดสินว่ายังต้องรออะไรอยู่</summary>
public sealed record TaskState(string Code, bool IsDone, bool WorkaroundDone);

/// <summary>สิ่งที่งานยังต้องรอ Code เป็นรหัสงาน หรือรหัสเอกสารเมื่อ IsDocument</summary>
public sealed record WaitingItem(string Code, bool IsDocument);

public static class TaskWaiting
{
    /// <summary>
    /// งานนี้ยังต้องรออะไร: งานก่อนหน้าที่ยังไม่เสร็จ และเอกสารที่ยังไม่ได้รับ
    /// งานก่อนหน้าถือว่าผ่านเมื่อเสร็จแล้ว หรือฝ่ายจัดของชั่วคราวให้แล้ว
    /// </summary>
    public static List<WaitingItem> WaitingFor(
        IEnumerable<string> dependsOn, string? requiresDocument,
        IReadOnlyDictionary<string, TaskState> tasks, IReadOnlySet<string> submittedDocuments)
    {
        var waits = dependsOn
            .Where(code => tasks.TryGetValue(code, out var t) && !t.IsDone && !t.WorkaroundDone)
            .Select(code => new WaitingItem(code, false))
            .ToList();
        if (requiresDocument is not null && !submittedDocuments.Contains(requiresDocument))
            waits.Add(new WaitingItem(requiresDocument, true));
        return waits;
    }
}
