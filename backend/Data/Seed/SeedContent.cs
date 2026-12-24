using Backend.Models;
using static Backend.Data.Seed.SeedIds;

namespace Backend.Data.Seed;

/// <summary>ตัวอย่างเป้าหมาย หัวข้อถามใคร และของรางวัล (SPEC ข้อ 12.6, 12.8 และ 8.8)</summary>
public static class SeedContent
{
    public static GoalSuggestion[] GoalSuggestions() =>
    [
        Goal("Frontend Developer", 1, "แก้หน้า login ให้ใช้บนมือถือได้", "เปิดบนจอกว้าง 360px แล้วไม่ล้น และ Buddy ตรวจแล้ว"),
        Goal("Frontend Developer", 2, "ส่งโค้ดให้ทีมตรวจด้วยตัวเอง 1 ครั้ง", "มีคนในทีมตรวจและรวมโค้ดแล้ว"),
        Goal("Frontend Developer", 3, "ทำหน้าแสดงรายการ 1 หน้าตั้งแต่ต้นจนจบ", "แสดงข้อมูลจริงได้ และจัดการตอนโหลดช้าหรือไม่มีข้อมูล"),
        Goal("Frontend Developer", 4, "แก้ปัญหาที่ผู้ใช้แจ้ง 2 เรื่อง", "คนแจ้งยืนยันว่าหายแล้ว"),
        Goal("*", 1, "อ่านคู่มืองานของทีม แล้วสรุปสิ่งที่ยังสงสัย", "ส่งคำถามให้หัวหน้าอย่างน้อย 3 ข้อ"),
    ];

    public static HelpTopic[] HelpTopics() =>
    [
        Topic(1, "งานที่ได้รับมอบหมาย", "ทำอะไรก่อน ทำถึงแค่ไหน", ContactType.Manager),
        Topic(2, "วิธีทำงานในทีม", "ส่งงานให้ตรวจยังไง ใช้เครื่องมืออะไร", ContactType.Buddy),
        Topic(3, "กินข้าว แต่งตัว เดินทาง", "กินที่ไหน แต่งตัวแบบไหน", ContactType.Buddy),
        Topic(4, "คอมพิวเตอร์และอีเมล", "เปิดไม่ได้ ลืมรหัสผ่าน", ContactType.User, Kong),
        Topic(5, "บัตร ที่จอดรถ อุปกรณ์สำนักงาน", "บัตรใช้ไม่ได้ ขออุปกรณ์เพิ่ม", ContactType.User, Nok),
        Topic(6, "เงินเดือนและบัญชีธนาคาร", "เปลี่ยนบัญชี เงินเข้าวันไหน", ContactType.User, Fon),
        Topic(7, "ลางานและสัญญาจ้าง", "ลาป่วยแจ้งใคร", ContactType.User, Prae),
        Topic(8, "เรื่องที่ไม่สบายใจจะคุยกับหัวหน้า", "เรื่องคน หรือเรื่องที่อยากปรึกษา", ContactType.User, Prae),
    ];

    /// <summary>รวม 31 ชิ้น งบสูงสุด 2,190 บาท</summary>
    public static Prize[] Prizes() =>
    [
        Prize(1, "กาแฟ 1 แก้ว", 10, 50),
        Prize(2, "คูปองข้าว 50 บาท", 8, 50),
        Prize(3, "สมุดโน้ต", 6, 60),
        Prize(4, "แก้วน้ำ", 4, 120),
        Prize(5, "กระเป๋าผ้า", 3, 150),
    ];

    private static GoalSuggestion Goal(string position, int periodNo, string title, string doneWhen) =>
        new() { Id = Guid.CreateVersion7(), Position = position, PeriodNo = periodNo, Title = title, DoneWhen = doneWhen };

    private static HelpTopic Topic(int order, string title, string hint, ContactType type, Guid? userId = null) =>
        new() { Id = Guid.CreateVersion7(), Title = title, Hint = hint, ContactType = type, ContactUserId = userId, SortOrder = order };

    private static Prize Prize(int order, string name, int stock, int cost) =>
        new() { Id = Guid.CreateVersion7(), Name = name, Stock = stock, UnitCost = cost, SortOrder = order, IsActive = true };
}
