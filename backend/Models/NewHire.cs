namespace Backend.Models;

/// <summary>คนที่ระบบ Manpower ส่งมา ยังไม่ใช่พนักงานใหม่ของเราจนกว่า HR จะกดรับ</summary>
public class ManpowerInboxItem
{
    public Guid Id { get; set; }
    public required string ExternalId { get; set; }
    public required string RequestNo { get; set; }
    public required string Title { get; set; }
    public required string FirstNameTh { get; set; }
    public required string LastNameTh { get; set; }
    public required string FirstNameEn { get; set; }
    public required string LastNameEn { get; set; }
    public required string Email { get; set; }
    public required string Phone { get; set; }
    public required string EmploymentType { get; set; }
    public DateOnly HiredOn { get; set; }
    public required string Position { get; set; }
    public required string TeamCode { get; set; }
    public required string Track { get; set; }
    public Guid ManagerId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly ReceivedOn { get; set; }
    public Guid? AcceptedNewHireId { get; set; }
}

public class NewHire
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public required string ManpowerExternalId { get; set; }
    public required string RequestNo { get; set; }
    public required string FirstName { get; set; }
    public required string LastName { get; set; }
    public string? Nickname { get; set; }
    public required string Email { get; set; }
    public required string Phone { get; set; }
    public required string EmploymentType { get; set; }
    public required string Position { get; set; }
    public required string TeamCode { get; set; }
    public required string Track { get; set; }
    public Guid ManagerId { get; set; }
    public Guid? BuddyId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly AcceptedOn { get; set; }
    public Guid AcceptedById { get; set; }

    public List<NewHireDocument> Documents { get; set; } = [];
    public List<ChecklistItem> ChecklistItems { get; set; } = [];
    public List<ScheduleItem> ScheduleItems { get; set; } = [];
    public List<CheckInPeriod> Periods { get; set; } = [];
    public List<Milestone> Milestones { get; set; } = [];

    /// <summary>ชื่อที่แสดง ถ้ามีชื่อเล่นใช้ชื่อเล่น เพราะ Manpower ไม่ได้ส่งชื่อเล่นมา</summary>
    public string DisplayName => Nickname ?? FirstName;
}

/// <summary>เอกสาร 8 รายการ ไม่มีไฟล์จริง เก็บแค่ว่าส่งแล้วหรือยัง</summary>
public class NewHireDocument
{
    public Guid NewHireId { get; set; }
    public required string Code { get; set; }
    public DateOnly? SubmittedOn { get; set; }
    public DateOnly? RemindedOn { get; set; }
}
