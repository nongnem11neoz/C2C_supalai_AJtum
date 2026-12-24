using Backend.Models;

namespace Backend.DTOs.Alerts;

/// <summary>
/// แจ้งเตือนที่หัวหน้าได้รับ ตั้งใจไม่มีช่อง privateNote และ helpTopicTitle เลย (ไม่ใช่แค่ค่าว่าง)
/// เป็นคนละ record กับของ HR จะได้ไม่มีทางหลุดข้อความลับไปถึงหัวหน้า (SPEC ข้อ 6.2)
/// </summary>
public sealed record ManagerAlertView(
    Guid Id, AlertType Type, Guid NewHireId, string NewHireName, string Title, string Suggestion, DateOnly CreatedOn);

/// <summary>แจ้งเตือนของ HR มีหัวข้อและข้อความที่พนักงานใหม่ส่งมากับปุ่ม "ไม่มีคนให้ถาม"</summary>
public sealed record HrAlertView(
    Guid Id, AlertType Type, Guid NewHireId, string NewHireName, string Title, string Suggestion, DateOnly CreatedOn,
    string? HelpTopicTitle, string? PrivateNote);

/// <summary>Note ตรวจความยาวใน Service หลังตัดช่องว่างหัวท้าย</summary>
public sealed record ResolveRequest(string? Note);
