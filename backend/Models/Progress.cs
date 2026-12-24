using Backend.Rules;

namespace Backend.Models;

/// <summary>รอบเป้าหมายและฟีดแบ็ก สร้างครบทุกรอบตั้งแต่ตอนรับเข้า</summary>
public class CheckInPeriod
{
    public Guid Id { get; set; }
    public Guid NewHireId { get; set; }
    public int No { get; set; }
    public DateOnly StartsOn { get; set; }
    public DateOnly DueOn { get; set; }
    public Cadence Cadence { get; set; }

    public List<Goal> Goals { get; set; } = [];
    public ProgressUpdate? Update { get; set; }
    public Feedback? Feedback { get; set; }
}

public class Goal
{
    public Guid Id { get; set; }
    public Guid PeriodId { get; set; }
    public required string Title { get; set; }
    public required string DoneWhen { get; set; }
    public bool IsFirstTask { get; set; }
    public DateOnly CreatedOn { get; set; }
    public DateOnly? DoneOn { get; set; }
}

/// <summary>ตัวอย่างเป้าหมายให้หัวหน้ากดใช้ Position เป็น "*" คือใช้กับทุกตำแหน่ง</summary>
public class GoalSuggestion
{
    public Guid Id { get; set; }
    public required string Position { get; set; }
    public int PeriodNo { get; set; }
    public required string Title { get; set; }
    public required string DoneWhen { get; set; }
}

/// <summary>สิ่งที่พนักงานใหม่เขียนเองในแต่ละรอบ</summary>
public class ProgressUpdate
{
    public Guid Id { get; set; }
    public Guid PeriodId { get; set; }
    public required string Finished { get; set; }
    public string? StuckWith { get; set; }
    public DateOnly UpdatedOn { get; set; }
}

public class Feedback
{
    public Guid Id { get; set; }
    public Guid PeriodId { get; set; }
    public Verdict Verdict { get; set; }
    public required string Message { get; set; }
    public string? NextStep { get; set; }
    public Guid GivenById { get; set; }
    public DateOnly GivenOn { get; set; }
    public DateOnly? ReadOn { get; set; }
}

/// <summary>นัดคุยสำคัญ วันที่ 60, 90 และก่อนครบ 119 วัน ไม่มีช่องผ่านหรือไม่ผ่าน</summary>
public class Milestone
{
    public Guid Id { get; set; }
    public Guid NewHireId { get; set; }
    public MilestoneKind Kind { get; set; }
    public DateOnly DueOn { get; set; }
    public DateOnly? HeldOn { get; set; }
    public string? Summary { get; set; }
    public string? Missing { get; set; }
}
