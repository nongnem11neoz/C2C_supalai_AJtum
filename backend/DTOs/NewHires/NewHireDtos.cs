using System.ComponentModel.DataAnnotations;
using Backend.Models;
using Backend.Rules;
using Backend.Services.DayOne;

namespace Backend.DTOs.NewHires;

public sealed record PersonRef(Guid Id, string Name);
public sealed record ContactRef(Guid Id, string Name, string Contact);

// ---------- inbox ----------
public sealed record InboxItemResponse(
    Guid Id, string RequestNo, string FullName, string Position, string TeamCode, string ManagerName,
    DateOnly StartDate, DateOnly ReceivedOn);

public sealed record PreviewTask(string Code, string Name, DateOnly StartBy, bool IsLate);
public sealed record PreviewGroup(string? DepartmentCode, string DepartmentName, IReadOnlyList<PreviewTask> Tasks);
public sealed record InboxPreviewResponse(Guid Id, string FullName, DateOnly StartDate, IReadOnlyList<PreviewGroup> Groups);
public sealed record AcceptResponse(Guid NewHireId);

// ---------- list และรายละเอียด ----------
public sealed record LatestFeedback(int PeriodNo, Verdict Verdict, DateOnly GivenOn);

/// <summary>1 แถวในตารางพนักงานใหม่ของ HR และหัวหน้า DayOne มีค่าเฉพาะ HR</summary>
public sealed record NewHireRow(
    Guid Id, string Name, string FullName, string Position, DateOnly StartDate, int DayNo, int Stage,
    DayOneBrief? DayOne, PersonRef? Buddy, int CurrentPeriodNo, DateOnly CurrentPeriodDueOn,
    LatestFeedback? LatestFeedback, string? LatestStuckWith, int PreparedCount);

public sealed record ManagerTask(string Code, string Name, ItemStatus Status, DateOnly StartBy, bool IsLate);

public sealed record NewHireDetail(
    Guid Id, string Name, string FullName, string Position, string TeamCode, string Email, string Phone,
    ContactRef Manager, ContactRef? Buddy, DateOnly StartDate, int DayNo, int Stage, bool Started,
    IReadOnlyList<ManagerTask> ManagerTasks);

public sealed record StartDateRequest(DateOnly StartDate);

/// <summary>หน้าแรกของพนักงานใหม่ PreparedCount กับ TotalCount นับเฉพาะงานของฝ่าย</summary>
public sealed record MeHomeResponse(
    string Name, DateOnly StartDate, int Stage, int DayNo, int DaysUntilStart, int PreparedCount, int TotalCount);

// ---------- จุดรับข้อมูลจาก Manpower ----------
/// <summary>
/// ข้อมูลที่ Manpower ส่งมา (สมมติฐาน ยังไม่ได้ยืนยันรูปแบบกับบริษัท) ช่องที่ไม่อยู่ในนี้ เช่น เลขบัตรประชาชน วันเกิด
/// จะถูกทิ้งตั้งแต่ตอนอ่าน JSON ไม่มีทางถูกบันทึก
/// </summary>
public sealed record ManpowerNewHireRequest(
    [Required, StringLength(50)] string ExternalId,
    [Required, StringLength(50)] string RequestNo,
    [Required, StringLength(30)] string Title,
    [Required, StringLength(100)] string FirstNameTh,
    [Required, StringLength(100)] string LastNameTh,
    [Required, StringLength(100)] string FirstNameEn,
    [Required, StringLength(100)] string LastNameEn,
    [Required, EmailAddress, StringLength(200)] string Email,
    [Required, StringLength(30)] string Phone,
    [Required, StringLength(50)] string EmploymentType,
    [Required] DateOnly? HiredOn,
    [Required, StringLength(100)] string Position,
    [Required, StringLength(30)] string TeamCode,
    [Required, StringLength(30)] string Track,
    [Required] Guid? ManagerId,
    [Required] DateOnly? StartDate);

public sealed record ManpowerReceived(Guid Id);
