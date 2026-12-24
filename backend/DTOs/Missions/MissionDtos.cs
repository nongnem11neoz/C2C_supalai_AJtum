using Backend.DTOs.People;

namespace Backend.DTOs.Missions;

// ---------- สิ่งที่ส่งมา (ช่องเป็น nullable ทั้งหมด จะได้ตรวจเองแล้วตอบ error รายช่องภาษาไทย) ----------

public sealed record HelloRequest(string? Nickname, string? Intro);

/// <summary>Items เป็น { notebook, email, card, desk } แต่ละช่องเป็น "ready", "late" หรือ "missing" Feeling 1–4</summary>
public sealed record Day1ReportRequest(Dictionary<string, string?>? Items, int? Feeling, string? Note);

public sealed record AskManagerRequest(List<string?>? Questions);

public sealed record MeetPersonRequest(string? Name, string? Topic);

public sealed record MeetThreeRequest(List<MeetPersonRequest?>? People);

// ---------- คำตอบที่ส่งแล้ว ใช้ทั้งหน้าพนักงานใหม่และหน้า HR หัวหน้า ----------

public sealed record HelloNote(string? Nickname, string Intro, DateOnly SubmittedOn);

/// <summary>รายงานวันแรก HR เห็นคนเดียว Feeling 1 แย่, 2 กังวล, 3 โอเค, 4 ตื่นเต้น</summary>
public sealed record Day1Items(string Notebook, string Email, string Card, string Desk);

public sealed record Day1Note(Day1Items Items, int Feeling, string? Note, DateOnly SubmittedOn);

public sealed record AskNote(IReadOnlyList<string> Questions, DateOnly SubmittedOn);

public sealed record MeetNote(IReadOnlyList<KnownPerson> People, DateOnly SubmittedOn);

// ---------- หน้า /me/missions ----------

/// <summary>
/// ภารกิจ 1 อย่าง State: "open" (ทำได้ตอนนี้), "locked" (ยังไม่เปิด), "done" (ส่งแล้ว)
/// OpensOn ว่างคือเปิดตั้งแต่รับเข้า คำตอบของตัวเองอยู่ในช่องของภารกิจนั้นช่องเดียว ช่องอื่นเป็น null
/// </summary>
public sealed record MissionView(
    string Code, string Title, string State, DateOnly? OpensOn, DateOnly? SubmittedOn,
    HelloNote? Hello, Day1Note? Day1Report, AskNote? AskManager, MeetNote? MeetThree);

/// <summary>Segments คือช่องของวงล้อตอนนี้ (ว่างคือของหมด) Coupons คือคูปองของตัวเองเท่านั้น</summary>
public sealed record MissionsResponse(
    int TicketsLeft, IReadOnlyList<MissionView> Missions, IReadOnlyList<WheelSegmentView> Segments, IReadOnlyList<CouponView> Coupons);

public sealed record MissionSubmitResponse(MissionView Mission, int TicketsLeft);

// ---------- หน้ารายละเอียดของ HR และหัวหน้า (คนละ DTO กรองที่ API) ----------

/// <summary>HR เห็นแนะนำตัว รายงานวันแรก คำถาม 3 ข้อ และจำนวนตั๋วที่ได้ทั้งหมด ไม่เห็นคนที่รู้จัก 3 คน ยังไม่ส่งเป็น null</summary>
public sealed record HrMissionNotes(string Name, HelloNote? Hello, Day1Note? Day1Report, AskNote? AskManager, int TicketCount);

/// <summary>หัวหน้าเห็นแค่แนะนำตัวและคำถาม 3 ข้อ ไม่มีช่องของรายงานวันแรก ความรู้สึก หรือตั๋วเลย</summary>
public sealed record ManagerMissionNotes(string Name, HelloNote? Hello, AskNote? AskManager);
