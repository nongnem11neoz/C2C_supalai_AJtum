using System.ComponentModel.DataAnnotations;
using Backend.Models;
using Backend.Rules;

namespace Backend.DTOs.Progress;

// ---------- ข้อมูลออก: GET /new-hires/{id}/progress (SPEC ข้อ 9.2) ----------

public sealed record GoalView(Guid Id, string Title, string DoneWhen, bool IsFirstTask, bool Done);

public sealed record UpdateView(string Finished, string? StuckWith, DateOnly UpdatedOn);

/// <summary>ReadOn มีค่าเมื่อพนักงานใหม่อ่านแล้ว หลังจากนั้นหัวหน้าแก้ไม่ได้</summary>
public sealed record FeedbackView(Verdict Verdict, string Message, string? NextStep, DateOnly GivenOn, DateOnly? ReadOn);

/// <summary>
/// 1 รอบ HasStarted เป็น false แปลว่ายังเขียนอัปเดตและให้ฟีดแบ็กไม่ได้
/// CanEditGoals คือรอบปัจจุบันหรือรอบถัดไปที่ยังไม่มีฟีดแบ็ก IsOverdue คือเลยกำหนดแล้วยังไม่มีฟีดแบ็ก
/// </summary>
public sealed record PeriodView(
    Guid Id, int No, Cadence Cadence, DateOnly StartsOn, DateOnly DueOn, bool HasStarted, bool IsOverdue, bool CanEditGoals,
    IReadOnlyList<GoalView> Goals, UpdateView? Update, FeedbackView? Feedback);

/// <summary>OpensOn คือวันแรกที่บันทึกนัดนี้ได้ (7 วันก่อนวันนัด) HeldOn มีค่าเมื่อบันทึกว่าคุยแล้ว</summary>
public sealed record MilestoneView(
    Guid Id, MilestoneKind Kind, DateOnly DueOn, DateOnly OpensOn, DateOnly? HeldOn, string? Summary, string? Missing);

public sealed record LatestFeedbackView(
    Guid PeriodId, int PeriodNo, Verdict Verdict, string Message, string? NextStep, DateOnly GivenOn, DateOnly? ReadOn);

/// <summary>Kind เป็น "period" (ครบกำหนดฟีดแบ็กของรอบ PeriodNo) หรือชื่อนัด "day_60", "day_90", "final"</summary>
public sealed record NextTalk(string Kind, DateOnly On, int? PeriodNo);

/// <summary>
/// FeedbackPeriodNo คือรอบที่ฟอร์มฟีดแบ็กของหัวหน้าเปิดให้ก่อน: รอบที่เลยกำหนดตามกฎแจ้งเตือน ถ้าไม่มีใช้รอบปัจจุบัน
/// FirstFeedbackOn คือวันครบกำหนดของรอบ 1 ใช้บอกพนักงานใหม่ที่ยังไม่มีฟีดแบ็กว่าจะได้รับครั้งแรกวันไหน
/// </summary>
public sealed record ProgressResponse(
    Guid NewHireId, string NewHireName, string Position, DateOnly Today, DateOnly StartDate,
    int DayNo, int DaysLeft, int Stage, int CurrentPeriodNo, int FeedbackPeriodNo, DateOnly FirstFeedbackOn,
    LatestFeedbackView? LatestFeedback, NextTalk? NextTalk,
    IReadOnlyList<PeriodView> Periods, IReadOnlyList<MilestoneView> Milestones);

public sealed record GoalSuggestionView(Guid Id, string Title, string DoneWhen);

// ---------- ข้อมูลเข้า ----------

public sealed record GoalRequest(
    [Required, StringLength(120, MinimumLength = 5)] string Title,
    [Required, StringLength(200, MinimumLength = 5)] string DoneWhen,
    bool IsFirstTask);

public sealed record GoalDoneRequest(bool Done);

public sealed record UpdateRequest(
    [Required, StringLength(500, MinimumLength = 10)] string Finished,
    [StringLength(300)] string? StuckWith);

/// <summary>NextStep บังคับเมื่อเลือก adjust ตรวจใน Service เพราะขึ้นกับช่องอื่น</summary>
public sealed record FeedbackRequest(
    [Required] Verdict? Verdict,
    [Required, StringLength(500, MinimumLength = 10)] string Message,
    [StringLength(300)] string? NextStep);

/// <summary>Missing บังคับเฉพาะนัดวันที่ 90 ตรวจใน Service เพราะขึ้นกับชนิดของนัด</summary>
public sealed record MilestoneRequest(
    [Required, StringLength(500, MinimumLength = 10)] string Summary,
    [StringLength(500)] string? Missing);
