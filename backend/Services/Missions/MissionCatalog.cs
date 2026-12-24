using Backend.Rules;

namespace Backend.Services.Missions;

/// <summary>ภารกิจ 4 อย่างในข้อ 8.8 ชื่อ และวันที่เปิด คิดจากวันเริ่มงาน</summary>
public static class MissionCatalog
{
    public const string Hello = "hello", Day1Report = "day1_report", AskManager = "ask_manager", MeetThree = "meet_three";

    public static readonly (string Code, string Title)[] All =
    [
        (Hello, "แนะนำตัวให้ทีมรู้จัก"),
        (Day1Report, "รายงานวันแรก"),
        (AskManager, "จดคำถาม 3 ข้อส่งให้หัวหน้า"),
        (MeetThree, "รู้จักคนในทีม 3 คน"),
    ];

    public static bool Exists(string code) => All.Any(m => m.Code == code);

    /// <summary>วันเปิด: แนะนำตัวเปิดตั้งแต่รับเข้า (null), รายงานวันแรกวันเริ่มงาน, คำถาม 3 ข้อ WD 2, รู้จักคน 3 คน WD 4</summary>
    public static DateOnly? OpensOn(string code, DateOnly startDate, WorkdayCalendar cal) => code switch
    {
        Day1Report => startDate,
        AskManager => cal.NthWorkday(startDate, 2),
        MeetThree => cal.NthWorkday(startDate, 4),
        _ => null,
    };
}
