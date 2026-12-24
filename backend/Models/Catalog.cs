namespace Backend.Models;

/// <summary>ชื่อฝ่ายที่แสดงให้คนอ่าน รหัสฝ่ายเก็บในฐานข้อมูล ชื่อเก็บไว้ที่นี่ที่เดียว</summary>
public static class Departments
{
    public const string It = "it", Admin = "admin", Finance = "finance", Hr = "hr";

    /// <summary>ลำดับที่ใช้แสดงงานแยกตามฝ่าย</summary>
    public static readonly string[] Order = [It, Admin, Finance, Hr];

    public static string NameOf(string? code) => code switch
    {
        It => "IT",
        Admin => "ธุรการ",
        Finance => "การเงิน",
        Hr => "HR",
        _ => "หัวหน้า",
    };

    /// <summary>"ฝ่าย IT", "ฝ่ายธุรการ" ชื่อภาษาอังกฤษเว้นวรรคหลังคำว่าฝ่าย</summary>
    public static string FullNameOf(string code)
    {
        var name = NameOf(code);
        return name.All(char.IsAscii) ? $"ฝ่าย {name}" : $"ฝ่าย{name}";
    }
}

/// <summary>ชื่อทีมที่ใช้ในข้อความ เช่น "หัวหน้าทีมเว็บ" ทีมที่ไม่รู้จักใช้รหัสทีมแทน</summary>
public static class Teams
{
    public static string NameOf(string? code) => code switch
    {
        "web" => "เว็บ",
        "data" => "ข้อมูล",
        _ => code ?? "",
    };
}

/// <summary>
/// ข้อความบอกว่าคนนี้อยู่ฝ่ายไหน ทีมไหน เช่น "ก้อง (ฝ่าย IT)", "เอก (หัวหน้าทีมเว็บ)"
/// ใช้ที่หน้า login ช่องสลับผู้ใช้ และหัวเว็บ หน้าเว็บจะได้ไม่ต้องเขียนชื่อคนตายตัว
/// </summary>
public static class UserLabels
{
    public static string Of(User u, string? displayName = null)
    {
        var name = displayName ?? u.Name;
        return u.Role switch
        {
            UserRole.Department when u.DepartmentCode is not null => $"{name} ({Departments.FullNameOf(u.DepartmentCode)})",
            UserRole.Manager => $"{name} (หัวหน้าทีม{Teams.NameOf(u.TeamCode)})",
            UserRole.Hr => $"{name} (HR)",
            UserRole.NewHire => $"{name} (พนักงานใหม่)",
            _ => name,
        };
    }
}

/// <summary>เอกสาร 8 รายการที่พนักงานใหม่ต้องส่ง (SPEC ข้อ 12.3) ไม่มีไฟล์จริง เก็บแค่ว่าส่งแล้วหรือยัง</summary>
public static class DocumentCatalog
{
    public static readonly (string Code, string Name)[] All =
    [
        ("contract", "สัญญาจ้าง"),
        ("id_card", "สำเนาบัตรประชาชน"),
        ("house_reg", "ทะเบียนบ้าน"),
        ("degree", "วุฒิการศึกษา"),
        ("bankbook", "หน้าสมุดบัญชี"),
        ("photo", "รูปถ่าย"),
        ("medical", "ใบรับรองแพทย์"),
        ("tax_form", "แบบลดหย่อนภาษี"),
    ];

    public static string NameOf(string code) => All.FirstOrDefault(d => d.Code == code).Name ?? code;
    public static bool Exists(string code) => All.Any(d => d.Code == code);
}
