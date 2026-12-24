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
