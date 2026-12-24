using Backend.Rules;

namespace Backend.Models;

/// <summary>แม่แบบงานเตรียมรับพนักงานใหม่ ของแต่ละสาย (Track) เช่น office</summary>
public class ChecklistTemplate
{
    public required string Code { get; set; }
    public required string Track { get; set; }
    public required string Name { get; set; }
    public OwnerType OwnerType { get; set; }
    public string? DepartmentCode { get; set; }
    public int LeadWorkdays { get; set; }
    public int TypicalDays { get; set; }
    public string[] DependsOn { get; set; } = [];
    public string? RequiresDocument { get; set; }
    public string? WorkaroundName { get; set; }
    /// <summary>0 เมื่อไม่มีทางแก้ชั่วคราว</summary>
    public int WorkaroundDays { get; set; }
    public CompletedBy CompletedBy { get; set; }
    public int SortOrder { get; set; }
}

/// <summary>งานของพนักงานใหม่ 1 คน คัดลอกค่าจากแม่แบบมาเก็บ แก้แม่แบบทีหลังจะได้ไม่กระทบคนที่รับไปแล้ว</summary>
public class ChecklistItem
{
    public Guid Id { get; set; }
    public Guid NewHireId { get; set; }
    public required string TemplateCode { get; set; }
    public required string Name { get; set; }
    public OwnerType OwnerType { get; set; }
    public string? DepartmentCode { get; set; }
    public int LeadWorkdays { get; set; }
    public int TypicalDays { get; set; }
    public string[] DependsOn { get; set; } = [];
    public string? RequiresDocument { get; set; }
    public string? WorkaroundName { get; set; }
    public int WorkaroundDays { get; set; }
    public CompletedBy CompletedBy { get; set; }
    public int SortOrder { get; set; }
    public DateOnly StartBy { get; set; }
    public ItemStatus Status { get; set; } = ItemStatus.Todo;
    public DateOnly? StartedOn { get; set; }
    public DateOnly? DoneOn { get; set; }
    public Guid? DoneById { get; set; }
    public DateOnly? WorkaroundRequestedOn { get; set; }
    public DateOnly? WorkaroundDoneOn { get; set; }
}
