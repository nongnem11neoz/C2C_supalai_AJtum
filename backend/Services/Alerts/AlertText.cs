using System.Globalization;

namespace Backend.Services.Alerts;

/// <summary>ข้อความของแจ้งเตือนตาม SPEC ข้อ 8.7 แยกไว้ที่เดียวจะได้แก้คำง่ายและเทสต์ได้</summary>
public static class AlertText
{
    private static readonly CultureInfo Thai = new("th-TH");

    /// <summary>เดือนเดียวกัน "18–22 ม.ค." คนละเดือน "25 ธ.ค.–7 ม.ค." ใช้ขีดยาว (–) ตาม SPEC</summary>
    public static string Range(DateOnly from, DateOnly to) =>
        from.Month == to.Month && from.Year == to.Year
            ? $"{from.Day}–{to.ToString("d MMM", Thai)}"
            : $"{from.ToString("d MMM", Thai)}–{to.ToString("d MMM", Thai)}";

    public static string FeedbackTitle(string name, DateOnly from, DateOnly to) => $"{name}ยังไม่ได้รับฟีดแบ็กของรอบ {Range(from, to)}";

    /// <summary>stuck คือเรื่องที่ติดล่าสุดจากรอบที่ยังไม่ได้ฟีดแบ็ก ไม่มีให้ชวนถามแทน</summary>
    public static string FeedbackSuggestion(string name, string? stuck) => stuck is null
        ? "นัดคุยสั้นๆ 10 นาที เริ่มจากถามว่ารอบนี้ติดเรื่องอะไรบ้าง"
        : $"นัดคุยสั้นๆ 10 นาที {name}เขียนไว้ว่าติดเรื่อง \"{stuck}\"";

    public static string NoBuddyTitle(string name, int workdaysLeft, bool started) => started
        ? $"{name}เริ่มงานแล้วแต่ยังไม่มี Buddy"
        : $"{name}ยังไม่มี Buddy เหลือ {workdaysLeft} วันทำการก่อนเริ่มงาน";

    public const string NoBuddySuggestion = "เลือกคนในทีมที่ช่วยตอบเรื่องทั่วไป หรือบอกหัวหน้าให้เลือก";
}
