namespace Backend.Services.DayOne;

/// <summary>ผลซ้อมวันแรกแบบย่อ ใช้ในตารางหน้า HR (Started = เริ่มงานแล้ว ไม่ต้องจำลอง)</summary>
public sealed record DayOneBrief(int BlockedSlots, int AtRiskSlots, bool Started);

/// <summary>
/// จุดเชื่อมระหว่างฟีเจอร์: หน้า HR ขอผลซ้อมวันแรกแบบย่อของหลายคนพร้อมกัน
/// ตัวจริงคือ DayOneSummary ส่วน NoDayOneSummary เก็บไว้ให้เทสต์หรือฟีเจอร์ที่ไม่ต้องจำลอง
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

/// <summary>ตัวจริง: จำลองด้วย DayOneService ตัวเดียวกับหน้าซ้อมวันแรก ตัวเลขในตารางกับในหน้าจะตรงกันเสมอ</summary>
public sealed class DayOneSummary(DayOneService dayOne) : IDayOneSummary
{
    public async Task<IReadOnlyDictionary<Guid, DayOneBrief?>> GetAsync(IReadOnlyCollection<Guid> newHireIds) =>
        await dayOne.BriefsAsync(newHireIds);
}
