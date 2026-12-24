using Backend.Models;
using Backend.Rules;

namespace Backend.Services.People;

/// <summary>
/// กฎของ Buddy และเรื่องนี้ถามใคร (SPEC ข้อ 8.6) ไม่ยุ่งกับฐานข้อมูล จะได้ทดสอบและอธิบายง่าย
/// อยู่ในโฟลเดอร์ของฟีเจอร์ People เพราะ Rules/ เป็นไฟล์ของคน A (SPEC ข้อ 5.2)
/// </summary>
public static class PeopleRules
{
    /// <summary>Buddy 1 คนดูแลพนักงานใหม่ที่ยังไม่ครบ 119 วันได้พร้อมกันไม่เกิน 2 คน จะได้มีเวลาช่วยจริง</summary>
    public const int MaxBuddyLoad = 2, NoteMaxLength = 300;

    /// <summary>ยังนับว่าดูแลอยู่ไหม: ยังไม่เกินวันที่ 119 รวมคนที่ยังไม่เริ่มงาน เพราะ Buddy ต้องเตรียมต้อนรับด้วย</summary>
    public static bool IsActiveLoad(DateOnly startDate, DateOnly today) =>
        ProbationPlanner.DayNo(startDate, today) <= OnboardingTimeline.ProbationDays;

    public static bool IsFull(int activeCount) => activeCount >= MaxBuddyLoad;

    /// <summary>เป็น Buddy ได้: พนักงานทั่วไป (employee) ทีมเดียวกัน และไม่ใช่หัวหน้าของคนนั้น</summary>
    public static bool CanBeBuddy(User user, NewHire newHire) =>
        user.Role == UserRole.Employee && user.TeamCode == newHire.TeamCode && user.Id != newHire.ManagerId;

    /// <summary>
    /// หัวข้อแจ้งเตือน "{ชื่อ}ไม่มีคนให้ถามเรื่อง{หัวข้อ}" หัวข้อที่ขึ้นต้นด้วย "เรื่อง" อยู่แล้วไม่เติมซ้ำ
    /// เช่น "เรื่องที่ไม่สบายใจ..." ได้ "ปาล์มไม่มีคนให้ถามเรื่องที่ไม่สบายใจ..." ไม่ใช่ "เรื่องเรื่อง"
    /// </summary>
    public static string NoOneToAskTitle(string name, string topicTitle) =>
        topicTitle.StartsWith("เรื่อง") ? $"{name}ไม่มีคนให้ถาม{topicTitle}" : $"{name}ไม่มีคนให้ถามเรื่อง{topicTitle}";

    public static string NoOneToAskSuggestion(string name) => $"ติดต่อ{name}เพื่อหาคนตอบเรื่องนี้ แล้วบันทึกว่าทำอะไรไป";

    /// <summary>
    /// ป้ายชื่อที่บอกว่าคนนี้เป็นใคร อยู่ฝ่ายไหน เช่น "ก้อง (ฝ่าย IT)", "แพร (ฝ่าย HR)", "เอก (หัวหน้าทีมเว็บ)"
    /// ทำเองที่นี่แทน UserLabels ของคน A เพราะหน้านี้ต้องการ "ฝ่าย HR" และ "Buddy · ตำแหน่ง"
    /// </summary>
    public static string Label(User u, bool isBuddy = false)
    {
        if (isBuddy) return $"{u.Name} (Buddy · {u.Position})";
        return u.Role switch
        {
            UserRole.Department or UserRole.Hr when u.DepartmentCode is not null => $"{u.Name} ({Departments.FullNameOf(u.DepartmentCode)})",
            UserRole.Manager => $"{u.Name} (หัวหน้าทีม{Teams.NameOf(u.TeamCode)})",
            _ => $"{u.Name} ({u.Position})",
        };
    }
}
