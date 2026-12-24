using System.ComponentModel.DataAnnotations;
using Backend.Rules;

namespace Backend.DTOs.DayOne;

/// <summary>1 ช่วงของวันแรก Pending คือชื่องานที่ยังค้าง CauseIds ชี้ไปที่ Causes</summary>
public sealed record DayOneSlot(
    TimeOnly StartTime, int Minutes, string Title, string Place, SlotState State, IReadOnlyList<string> Pending,
    IReadOnlyList<string> CauseIds);

/// <summary>
/// ต้นเหตุที่ทำให้ติด Id เป็นรหัสงาน หรือ "รหัสงาน:รหัสเอกสาร" เมื่อต้นเหตุคือเอกสารที่ยังไม่ได้ส่ง
/// WorkaroundName มีค่าเมื่องานนั้นมีทางแก้และยังไม่ได้ขอ (หน้าเว็บแสดงปุ่มขอทางแก้)
/// </summary>
public sealed record DayOneCause(
    string Id, Guid TaskId, string TaskName, int AffectedSlots, string? WorkaroundName, string? DocumentCode,
    string? DocumentName, DateOnly? RemindedOn, string Text);

/// <summary>ทางแก้ที่ HR ขอไว้ DoneOn มีค่าเมื่อฝ่ายจัดให้แล้ว (ยกเลิกไม่ได้) DepartmentName เช่น "IT"</summary>
public sealed record ActiveWorkaround(
    Guid TaskId, string TaskName, string WorkaroundName, string DepartmentName, DateOnly RequestedOn, DateOnly? DoneOn);

/// <summary>คนที่รอต้อนรับ WaitingFor คือชื่อหัวหน้าที่ต้องทำ (null เมื่อพร้อมแล้ว)</summary>
public sealed record DayOnePerson(string Code, string Label, bool Ready, string? WaitingFor);

/// <summary>
/// ผลซ้อมวันแรก StartDate คือวันที่ใช้จำลอง (วันที่ลองหรือวันเริ่มงานจริง) CurrentStartDate คือวันเริ่มงานที่บันทึกไว้
/// Started เป็น true เมื่อถึงวันเริ่มงานแล้ว ไม่จำลอง Slots ว่าง
/// </summary>
public sealed record DayOneResponse(
    DateOnly Today, DateOnly StartDate, DateOnly CurrentStartDate, bool IsTrial, bool Started,
    Guid NewHireId, string NewHireName, int WorkdaysLeft,
    int BlockedSlots, int AtRiskSlots, int WaitingMinutes, int PendingThings, int PendingPeople,
    DateOnly? EarliestClearDate,
    IReadOnlyList<DayOneSlot> Slots, IReadOnlyList<DayOneCause> Causes, IReadOnlyList<ActiveWorkaround> ActiveWorkarounds,
    IReadOnlyList<DayOnePerson> People);

public sealed record WorkaroundRequest(bool Requested);
public sealed record DocumentReminderRequest([Required, StringLength(30)] string Code);
