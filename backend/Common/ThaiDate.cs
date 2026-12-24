namespace Backend.Common;

/// <summary>
/// วันที่เป็นข้อความไทยแบบ พ.ศ. สำหรับข้อความที่ส่งให้คนอ่าน เช่น หัวข้อแจ้งเตือน
/// เขียนชื่อวันและเดือนเอง ไม่พึ่งการตั้งภาษาของเครื่อง จะได้ผลเหมือนกันทั้ง Windows และ Linux
/// </summary>
public static class ThaiDate
{
    private static readonly string[] Days = ["อาทิตย์", "จันทร์", "อังคาร", "พุธ", "พฤหัสบดี", "ศุกร์", "เสาร์"];
    private static readonly string[] Months =
        ["ม.ค.", "ก.พ.", "มี.ค.", "เม.ย.", "พ.ค.", "มิ.ย.", "ก.ค.", "ส.ค.", "ก.ย.", "ต.ค.", "พ.ย.", "ธ.ค."];

    /// <summary>"18 ม.ค."</summary>
    public static string Short(DateOnly d) => $"{d.Day} {Months[d.Month - 1]}";

    /// <summary>"18 ม.ค. 2570"</summary>
    public static string WithYear(DateOnly d) => $"{Short(d)} {d.Year + 543}";

    /// <summary>"จันทร์ 18 ม.ค. 2570"</summary>
    public static string Full(DateOnly d) => $"{Days[(int)d.DayOfWeek]} {WithYear(d)}";

    /// <summary>เดือนเดียวกัน "18–22 ม.ค." คนละเดือน "25 ธ.ค.–7 ม.ค."</summary>
    public static string Range(DateOnly from, DateOnly to) =>
        from.Month == to.Month && from.Year == to.Year
            ? $"{from.Day}–{Short(to)}"
            : $"{Short(from)}–{Short(to)}";
}
