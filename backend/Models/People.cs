namespace Backend.Models;

/// <summary>หัวข้อใน "เรื่องนี้ถามใคร" ContactUserId ใช้เมื่อ ContactType เป็น User</summary>
public class HelpTopic
{
    public Guid Id { get; set; }
    public required string Title { get; set; }
    public required string Hint { get; set; }
    public ContactType ContactType { get; set; }
    public Guid? ContactUserId { get; set; }
    public int SortOrder { get; set; }
}
