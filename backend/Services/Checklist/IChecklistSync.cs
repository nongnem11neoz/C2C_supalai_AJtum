namespace Backend.Services.Checklist;

/// <summary>
/// จุดเชื่อมระหว่างฟีเจอร์: ปรับสถานะงานของหัวหน้า 3 งาน (buddy, first_goal, first_task) ให้ตรงกับข้อมูลจริง
/// ฟีเจอร์อื่นเรียกหลังเลือก Buddy หรือแก้เป้าหมาย คน A ทำตัวจริงใน Phase 2
/// </summary>
public interface IChecklistSync
{
    Task SyncAutoItemsAsync(Guid newHireId);
}

/// <summary>ตัวชั่วคราวของ Phase 1 ยังไม่ทำอะไร</summary>
public sealed class NoChecklistSync : IChecklistSync
{
    public Task SyncAutoItemsAsync(Guid newHireId) => Task.CompletedTask;
}
