namespace Backend.Models;

public class Alert
{
    public Guid Id { get; set; }
    public AlertType Type { get; set; }
    public Guid NewHireId { get; set; }
    public UserRole RecipientRole { get; set; }
    public Guid? RecipientUserId { get; set; }
    public required string Title { get; set; }
    public required string Suggestion { get; set; }
    /// <summary>ข้อความที่พนักงานใหม่เขียนถึง HR หัวหน้าต้องไม่เห็น</summary>
    public string? PrivateNote { get; set; }
    public int? PeriodNo { get; set; }
    public Guid? HelpTopicId { get; set; }
    public DateOnly CreatedOn { get; set; }
    public DateOnly? ResolvedOn { get; set; }
    public Guid? ResolvedById { get; set; }
    public string? ResolutionNote { get; set; }
    /// <summary>วันที่พนักงานใหม่เปิดอ่านคำตอบของ HR ใช้กับ no_one_to_ask เท่านั้น ว่างคือยังไม่ได้อ่าน</summary>
    public DateOnly? AnswerReadOn { get; set; }
}
