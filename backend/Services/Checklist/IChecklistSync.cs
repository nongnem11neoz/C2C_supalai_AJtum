namespace Backend.Services.Checklist;

/// <summary>
/// จุดเชื่อมระหว่างฟีเจอร์: ปรับสถานะงานของหัวหน้า 3 งาน (buddy, first_goal, first_task) ให้ตรงกับข้อมูลจริง
/// ฟีเจอร์อื่นเรียกหลังเลือก Buddy หรือแก้เป้าหมาย (เรียกหลัง SaveChanges ของตัวเองแล้ว)
/// </summary>
public interface IChecklistSync
{
    Task SyncAutoItemsAsync(Guid newHireId);
}
