using System.Text.Json.Serialization;

namespace Backend.Models;

// enum ทุกตัวเก็บในฐานข้อมูลเป็นชื่อแบบ C# (เช่น "NewHire") และส่งออก API เป็น snake_case (เช่น "new_hire")
// สถานะงาน (ItemStatus) และความถี่รอบ (Cadence) ใช้ตัวเดียวกับใน Rules/ จะได้ไม่ต้องแปลงไปมา

public enum UserRole { Hr, Manager, Department, Employee, NewHire }

public enum OwnerType { Department, Manager }

public enum CompletedBy { Manual, Buddy, FirstGoal, FirstTask }

public enum Verdict { OnTrack, Adjust }

// ตัวเลขในชื่อไม่ถูกแยกด้วย _ อัตโนมัติ จึงต้องบอกชื่อที่ส่งออกเอง
public enum MilestoneKind
{
    [JsonStringEnumMemberName("day_60")] Day60,
    [JsonStringEnumMemberName("day_90")] Day90,
    Final,
}

public enum ContactType { Manager, Buddy, User }

public enum AlertType { FeedbackOverdue, NoBuddy, NoOneToAsk }
