namespace Backend.Services.DayOne;

/// <summary>ผลซ้อมวันแรกแบบย่อ ใช้ในตารางหน้า HR (Started = เริ่มงานแล้ว ไม่ต้องจำลอง)</summary>
public sealed record DayOneBrief(int BlockedSlots, int AtRiskSlots, bool Started);

/// <summary>
/// จุดเชื่อมระหว่างฟีเจอร์: หน้า HR ขอผลซ้อมวันแรกแบบย่อของหลายคนพร้อมกัน
/// คน B ทำตัวจริงใน Phase 3 ระหว่างนั้นค่าเป็น null และหน้าเว็บแสดง "-"
/// </summary>
public interface IDayOneSummary
{
    Task<IReadOnlyDictionary<Guid, DayOneBrief?>> GetAsync(IReadOnlyCollection<Guid> newHireIds);
}

public sealed class NoDayOneSummary : IDayOneSummary
{
    public Task<IReadOnlyDictionary<Guid, DayOneBrief?>> GetAsync(IReadOnlyCollection<Guid> newHireIds) =>
        Task.FromResult<IReadOnlyDictionary<Guid, DayOneBrief?>>(newHireIds.Distinct().ToDictionary(id => id, _ => (DayOneBrief?)null));
}
