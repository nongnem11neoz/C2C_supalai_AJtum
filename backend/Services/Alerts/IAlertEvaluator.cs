namespace Backend.Services.Alerts;

/// <summary>
/// จุดเชื่อมระหว่างฟีเจอร์: คิดแจ้งเตือนของพนักงานใหม่ 1 คนใหม่ตามกฎข้อ 8.7 เรียกซ้ำกี่ครั้งต้องไม่ได้แจ้งเตือนซ้ำ
/// เรียกเมื่อ: รับพนักงานใหม่, เลือกหรือเปลี่ยน Buddy, ให้ฟีดแบ็ก, เลื่อนวันเริ่มงาน, เลื่อนวันในเดโม, เริ่มเดโมใหม่
/// คน C ทำตัวจริงใน Phase 6
/// </summary>
public interface IAlertEvaluator
{
    Task EvaluateAsync(Guid newHireId);
}

public sealed class NoAlertEvaluator : IAlertEvaluator
{
    public Task EvaluateAsync(Guid newHireId) => Task.CompletedTask;
}
