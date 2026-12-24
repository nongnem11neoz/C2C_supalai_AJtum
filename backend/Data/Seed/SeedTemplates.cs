using Backend.Models;

namespace Backend.Data.Seed;

/// <summary>แม่แบบงานและตารางของสายออฟฟิศ (SPEC ข้อ 12.4 และ 12.5)</summary>
public static class SeedTemplates
{
    public const string Office = "office";

    public static ChecklistTemplate[] Checklist() =>
    [
        Dept(1, "email", "เปิดอีเมลบริษัท", "it", 5, 2),
        Dept(2, "notebook", "เตรียมโน้ตบุ๊ก", "it", 3, 6, workaround: ("ใช้เครื่องสำรองไปก่อน", 1)),
        Dept(3, "access", "เปิดสิทธิ์ระบบภายใน", "it", 1, 1, dependsOn: ["email", "notebook"]),
        Dept(4, "card", "ทำบัตรพนักงาน", "admin", 5, 2, document: "photo", workaround: ("ออกบัตรชั่วคราว", 1)),
        Dept(5, "parking", "จัดที่จอดรถ", "admin", 3, 1),
        Dept(6, "payroll", "ตั้งบัญชีเงินเดือน", "finance", 5, 2, document: "bankbook"),
        Dept(7, "orientation", "จัดรอบปฐมนิเทศ", "hr", 5, 1),
        Manager(8, "buddy", "เลือก Buddy", 5, CompletedBy.Buddy),
        Manager(9, "first_goal", "ตั้งเป้าหมายสัปดาห์แรก", 3, CompletedBy.FirstGoal),
        Manager(10, "first_task", "เตรียมงานชิ้นแรก", 3, CompletedBy.FirstTask),
    ];

    public static ScheduleTemplate[] Schedule() =>
    [
        Slot(1, 8, 30, 30, "รายงานตัว รับบัตรพนักงาน", "ล็อบบี้ ชั้น 1", "card"),
        Slot(1, 9, 0, 90, "ปฐมนิเทศ", "ห้องอบรม ชั้น 3", "orientation"),
        Slot(1, 10, 30, 30, "รับโน้ตบุ๊ก", "เคาน์เตอร์ IT ชั้น 5", "notebook"),
        Slot(1, 11, 0, 60, "เข้าอีเมลและระบบภายใน", "โต๊ะทำงาน ชั้น 8", "email", "access"),
        Slot(1, 12, 0, 90, "กินข้าวกับ Buddy", "โรงอาหาร ชั้น 2", "buddy"),
        Slot(1, 13, 30, 90, "คุยเป้าหมายกับหัวหน้า", "ห้องประชุม 8A", "first_goal"),
        Slot(1, 15, 0, 120, "เริ่มงานชิ้นแรก", "โต๊ะทำงาน ชั้น 8", "notebook", "access", "first_task"),
        Slot(2, 9, 30, 60, "ทำงานชิ้นแรกต่อ โดยมี Buddy นั่งด้วย", "โต๊ะทำงาน ชั้น 8"),
        Slot(2, 16, 30, 15, "คุยกับ Buddy ว่าวันนี้ติดอะไร", "โต๊ะทำงาน ชั้น 8"),
        Slot(3, 10, 0, 60, "เรียนรู้ระบบลางานและเบิกค่าใช้จ่าย", "ออนไลน์"),
        Slot(4, 12, 0, 60, "กินข้าวกับคนในทีม", "โรงอาหาร ชั้น 2"),
        Slot(4, 14, 0, 60, "ฟังภาพรวมงานของทีม", "ห้องประชุม 8A"),
        Slot(5, 15, 0, 15, "คุยกับหัวหน้า 15 นาที", "ห้องประชุม 8A"),
        Slot(6, 10, 0, 30, "ดูเป้าหมายสัปดาห์ที่ 2 กับหัวหน้า", "ห้องประชุม 8A"),
        Slot(8, 14, 0, 60, "รู้จักทีมที่ต้องทำงานด้วยกัน", "ห้องประชุม 8A"),
        Slot(10, 15, 0, 15, "คุยกับหัวหน้า 15 นาที", "ห้องประชุม 8A"),
        Slot(12, 10, 0, 60, "อบรมความปลอดภัยของข้อมูล", "ออนไลน์"),
        Slot(13, 14, 0, 30, "ทบทวนงานที่ทำไปกับ Buddy", "โต๊ะทำงาน ชั้น 8"),
        Slot(15, 15, 0, 15, "คุยกับหัวหน้า 15 นาที", "ห้องประชุม 8A"),
        Slot(17, 14, 0, 30, "เล่างานที่ทำให้ทีมฟัง", "ห้องประชุม 8A"),
        Slot(20, 15, 0, 30, "สรุปเดือนแรกกับหัวหน้า", "ห้องประชุม 8A"),
    ];

    private static ChecklistTemplate Dept(int order, string code, string name, string dept, int lead, int typical,
        string[]? dependsOn = null, string? document = null, (string Name, int Days)? workaround = null) => new()
    {
        Code = code, Track = Office, Name = name, OwnerType = OwnerType.Department, DepartmentCode = dept,
        LeadWorkdays = lead, TypicalDays = typical, DependsOn = dependsOn ?? [], RequiresDocument = document,
        WorkaroundName = workaround?.Name, WorkaroundDays = workaround?.Days ?? 0, CompletedBy = CompletedBy.Manual, SortOrder = order,
    };

    private static ChecklistTemplate Manager(int order, string code, string name, int lead, CompletedBy by) => new()
    {
        Code = code, Track = Office, Name = name, OwnerType = OwnerType.Manager,
        LeadWorkdays = lead, TypicalDays = 1, CompletedBy = by, SortOrder = order,
    };

    private static ScheduleTemplate Slot(int workday, int hour, int minute, int minutes, string title, string place, params string[] needs) => new()
    {
        Id = Guid.CreateVersion7(), Track = Office, WorkdayNo = workday, StartTime = new(hour, minute),
        Minutes = minutes, Title = title, Place = place, Needs = needs,
    };
}
