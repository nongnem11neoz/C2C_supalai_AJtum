using System.ComponentModel.DataAnnotations;

namespace Backend.DTOs.People;

// ---------- Buddy ----------

/// <summary>
/// คนที่เลือกเป็น Buddy ได้ 1 คน ActiveCount คือจำนวนพนักงานใหม่ที่ดูแลอยู่ (ไม่นับคนที่กำลังเลือกให้)
/// IsFull เป็น true เมื่อดูแลครบ 2 คนแล้ว หน้าเว็บแสดงแต่กดไม่ได้ IsCurrent คือ Buddy คนปัจจุบัน
/// </summary>
public sealed record BuddyCandidate(
    Guid UserId, string Name, string Position, string TeamName, string Contact, int ActiveCount, bool IsFull, bool IsCurrent);

/// <summary>UserId เป็น nullable เพื่อให้ไม่ส่งมาแล้วได้ 400 รายช่อง แทนที่จะได้ Guid ว่าง</summary>
public sealed record BuddyRequest([Required] Guid? UserId);

// ---------- เรื่องนี้ถามใคร ----------

/// <summary>คน 1 คนที่พนักงานใหม่ติดต่อได้ Label เช่น "ก้อง (ฝ่าย IT)", "มิ้นท์ (Buddy · Frontend Developer)"</summary>
public sealed record PersonContact(Guid Id, string Name, string Label, string Contact);

/// <summary>
/// เรื่องที่พนักงานใหม่ส่งถึง HR 1 ครั้ง Note คือข้อความของพนักงานใหม่เอง Answer คือสิ่งที่ HR ตอบ (ยังไม่ตอบเป็น null)
/// AnswerReadOn ว่างแต่มี Answer แล้ว แปลว่าเป็นคำตอบใหม่ที่ยังไม่ได้อ่าน (กระดิ่งของพนักงานใหม่นับจากตรงนี้)
/// </summary>
public sealed record AskView(Guid Id, DateOnly SentOn, string? Note, DateOnly? AnsweredOn, string? Answer, DateOnly? AnswerReadOn);

/// <summary>
/// 1 หัวข้อ ContactType เป็น "manager", "buddy" หรือ "user" Contact เป็น null เมื่อผูกกับ Buddy แต่ยังไม่มี Buddy
/// Pending คือเรื่องที่ส่งแล้วและ HR ยังไม่ตอบ LastAnswered คือเรื่องล่าสุดที่ HR ตอบแล้ว มีได้ทั้งคู่พร้อมกัน
/// </summary>
public sealed record HelpTopicView(
    Guid Id, string Title, string Hint, string ContactType, PersonContact? Contact, AskView? Pending, AskView? LastAnswered);

public sealed record KnownPerson(string Name, string Topic);

public sealed record PeopleResponse(
    PersonContact Manager, PersonContact? Buddy, IReadOnlyList<HelpTopicView> Topics, IReadOnlyList<KnownPerson> KnownPeople);

/// <summary>Note ตรวจความยาวใน Service หลังตัดช่องว่างหัวท้าย</summary>
public sealed record NoOneToAskRequest([Required] Guid? HelpTopicId, string? Note);
