using System.ComponentModel.DataAnnotations;
using Backend.DTOs.People;

namespace Backend.DTOs.Schedule;

/// <summary>
/// รายการ 1 รายการในตารางเดือนแรก EndTime คิดจาก StartTime + Minutes ให้แล้ว หน้าเว็บไม่ต้องคิดเวลาเอง
/// CanTick เป็น true เมื่อถึงวันของรายการแล้วและตารางยังไม่จบ (decisions Phase 7 ข้อ 3, 4)
/// </summary>
public sealed record ScheduleItemView(
    Guid Id, DateOnly Date, TimeOnly StartTime, TimeOnly EndTime, string Title, string Place, bool Done, bool CanTick);

/// <summary>
/// กลุ่มของตาราง Kind: "first_day" (วันแรก รายชั่วโมง), "day" (WD 2–5 กลุ่มละวัน), "week" (WD 6–20 กลุ่มละ 5 วันทำการ)
/// WeekNo มีเฉพาะ "week" (2, 3, 4) From และ To คือวันทำการแรกและสุดท้ายของกลุ่ม IsToday คือวันนี้อยู่ในกลุ่มนี้
/// </summary>
public sealed record ScheduleGroup(string Kind, int? WeekNo, DateOnly From, DateOnly To, bool IsToday, IReadOnlyList<ScheduleItemView> Items);

/// <summary>สรุปเดือนแรก TotalCount นับจากรายการจริง FeedbackCount นับรอบที่ครบกำหนดภายใน WD 20 และได้ฟีดแบ็กแล้ว</summary>
public sealed record ScheduleSummary(int TickedCount, int TotalCount, int FeedbackCount, IReadOnlyList<KnownPerson> KnownPeople);

/// <summary>
/// หน้า /me/schedule และ TodayCard ใช้ข้อมูลชุดนี้ชุดเดียว TodayItems คือรายการของวันนี้
/// NextItem คือรายการแรกหลังวันนี้ (ก่อนเริ่มงานคือรายการแรกของวันแรก) Summary มีเมื่อ IsFinished เป็น true
/// </summary>
public sealed record ScheduleResponse(
    DateOnly Today, DateOnly StartDate, bool IsFinished, IReadOnlyList<ScheduleGroup> Groups,
    IReadOnlyList<ScheduleItemView> TodayItems, ScheduleItemView? NextItem, ScheduleSummary? Summary);

/// <summary>Done เป็น nullable เพื่อให้ไม่ส่งมาแล้วได้ 400 รายช่อง แทนที่จะได้ false</summary>
public sealed record ScheduleTickRequest([Required] bool? Done);
