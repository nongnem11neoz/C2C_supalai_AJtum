namespace Backend.Models;

public class User
{
    public Guid Id { get; set; }
    /// <summary>ชื่อสั้นที่แสดงในหน้าเว็บ เช่น "แพร"</summary>
    public required string Name { get; set; }
    public required string FullName { get; set; }
    public UserRole Role { get; set; }
    public string? DepartmentCode { get; set; }
    public string? TeamCode { get; set; }
    public required string Position { get; set; }
    /// <summary>ช่องทางติดต่อ เช่น "prae@example.com" (ใช้อีเมล เพราะพนักงานใหม่ที่ยังไม่เข้างานโทรเบอร์ภายในไม่ได้)</summary>
    public required string Contact { get; set; }
}

public class AppSetting
{
    public required string Key { get; set; }
    public required string Value { get; set; }
}
