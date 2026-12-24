namespace Backend.Models;

/// <summary>แม่แบบตารางเดือนแรก อ้างเป็นวันทำการที่ 1 ถึง 20 (WorkdayNo)</summary>
public class ScheduleTemplate
{
    public Guid Id { get; set; }
    public required string Track { get; set; }
    public int WorkdayNo { get; set; }
    public TimeOnly StartTime { get; set; }
    public int Minutes { get; set; }
    public required string Title { get; set; }
    public required string Place { get; set; }
    /// <summary>รหัสงานที่ต้องเสร็จก่อนช่วงนี้ ใช้ในการซ้อมวันแรก</summary>
    public string[] Needs { get; set; } = [];
}

public class ScheduleItem
{
    public Guid Id { get; set; }
    public Guid NewHireId { get; set; }
    public int WorkdayNo { get; set; }
    public DateOnly Date { get; set; }
    public TimeOnly StartTime { get; set; }
    public int Minutes { get; set; }
    public required string Title { get; set; }
    public required string Place { get; set; }
    public string[] Needs { get; set; } = [];
    public DateOnly? DoneOn { get; set; }
}
