using Backend.Models;
using static Backend.Data.Seed.SeedIds;

namespace Backend.Data.Seed;

/// <summary>ผู้ใช้และพนักงานใหม่ตัวอย่าง (SPEC ข้อ 12.1 และ 12.2) ทั้งหมดเป็นข้อมูลสมมติ</summary>
public static class SeedPeople
{
    public static User[] Users() =>
    [
        Staff(Prae, "แพร", "แพร สุขสม", UserRole.Hr, "hr", null, "เจ้าหน้าที่ฝ่ายบุคคล", "prae@example.com"),
        Staff(Ake, "เอก", "เอก ทองดี", UserRole.Manager, null, "web", "หัวหน้าทีมพัฒนาเว็บ", "ake@example.com"),
        Staff(Pui, "ปุ้ย", "ปุ้ย มีสุข", UserRole.Manager, null, "data", "หัวหน้าทีมข้อมูล", "pui@example.com"),
        Staff(Kong, "ก้อง", "ก้อง ระบบดี", UserRole.Department, "it", null, "เจ้าหน้าที่ดูแลระบบ", "kong@example.com"),
        Staff(Nok, "นก", "นก ใจเย็น", UserRole.Department, "admin", null, "เจ้าหน้าที่ธุรการ", "nok@example.com"),
        Staff(Fon, "ฝน", "ฝน ละเอียด", UserRole.Department, "finance", null, "เจ้าหน้าที่การเงิน", "fon@example.com"),
        Staff(Mint, "มิ้นท์", "มิ้นท์ ขยันดี", UserRole.Employee, null, "web", "Frontend Developer", "mint@example.com"),
        Staff(Boss, "บอส", "บอส ตรวจดี", UserRole.Employee, null, "web", "QA Engineer", "boss@example.com"),
        Staff(June, "จูน", "จูน รู้ข้อมูล", UserRole.Employee, null, "data", "Data Analyst", "june@example.com"),
        Staff(PalmUser, "ปาล์ม", "ปาล์ม ตั้งใจดี", UserRole.NewHire, null, "web", "Frontend Developer", "palm.t@example.com"),
        Staff(NatUser, "นัท", "ณัฐพล รักงาน", UserRole.NewHire, null, "web", "QA Tester", "nattaphon.r@example.com"),
    ];

    /// <summary>ปาล์มรับเข้าแล้ว 8 ม.ค. 2570 งาน เอกสาร ตาราง และรอบ สร้างด้วย NewHireFactory ใน DemoSeeder</summary>
    public static NewHire Palm() =>
        new()
        {
            Id = Guid.CreateVersion7(), UserId = PalmUser, ManpowerExternalId = "NH-1001", RequestNo = "MP-2570-009",
            FirstName = "ปาล์ม", LastName = "ตั้งใจดี", Email = "palm.t@example.com", Phone = "080-000-1001",
            EmploymentType = "พนักงานประจำ", Position = "Frontend Developer", TeamCode = "web", Track = "office",
            ManagerId = Ake, StartDate = new(2027, 1, 18), AcceptedOn = new(2027, 1, 8), AcceptedById = Prae,
        };

    /// <summary>นัทรับเข้าแล้ว 5 ต.ค. 2569 เริ่มงาน 16 ต.ค. 2569 มีบอสเป็น Buddy</summary>
    public static NewHire Nat() =>
        new()
        {
            Id = Guid.CreateVersion7(), UserId = NatUser, ManpowerExternalId = "NH-0987", RequestNo = "MP-2569-102",
            FirstName = "ณัฐพล", LastName = "รักงาน", Nickname = "นัท", Email = "nattaphon.r@example.com", Phone = "080-000-0987",
            EmploymentType = "พนักงานประจำ", Position = "QA Tester", TeamCode = "web", Track = "office",
            ManagerId = Ake, BuddyId = Boss, StartDate = new(2026, 10, 16), AcceptedOn = new(2026, 10, 5), AcceptedById = Prae,
        };

    /// <summary>เมษา รออยู่ใน inbox ให้ HR กดรับในเดโม</summary>
    public static ManpowerInboxItem[] Inbox() =>
    [
        new()
        {
            Id = Guid.CreateVersion7(), ExternalId = "NH-1002", RequestNo = "MP-2570-014", Title = "นางสาว",
            FirstNameTh = "เมษา", LastNameTh = "แสงดี", FirstNameEn = "Mesa", LastNameEn = "Saengdee",
            Email = "mesa.s@example.com", Phone = "080-000-1002", EmploymentType = "พนักงานประจำ",
            HiredOn = new(2027, 1, 11), Position = "Data Analyst", TeamCode = "data", Track = "office",
            ManagerId = Pui, StartDate = new(2027, 2, 1), ReceivedOn = new(2027, 1, 12),
        },
    ];

    private static User Staff(Guid id, string name, string fullName, UserRole role, string? dept, string? team, string position, string contact) =>
        new() { Id = id, Name = name, FullName = fullName, Role = role, DepartmentCode = dept, TeamCode = team, Position = position, Contact = contact };
}
