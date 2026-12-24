using Backend.Common;
using Backend.DTOs.Missions;
using Backend.DTOs.People;

namespace Backend.Services.Missions;

/// <summary>
/// ตรวจสิ่งที่ส่งในภารกิจตามตารางข้อ 8.8 ตัดช่องว่างหัวท้ายก่อนตรวจความยาวทุกช่อง
/// เก็บ error ทุกช่องแล้วตอบทีเดียว หน้าเว็บจะได้บอกได้ว่าขาดช่องไหนบ้าง ผ่านแล้วคืนค่าที่ตัดช่องว่างแล้วไว้บันทึก
/// </summary>
public static class MissionValidator
{
    private static readonly string[] ItemStates = ["ready", "late", "missing"];

    public static HelloNote Hello(HelloRequest r, DateOnly today)
    {
        var errors = new Errors();
        var nickname = Clean(r.Nickname);
        var intro = Clean(r.Intro);
        if (nickname.Length > 20) errors.Add("nickname", "ชื่อเล่นยาวได้ไม่เกิน 20 ตัวอักษร");
        if (intro.Length is < 10 or > 300) errors.Add("intro", "แนะนำตัว 10–300 ตัวอักษร");
        errors.ThrowIfAny();
        return new HelloNote(nickname.Length == 0 ? null : nickname, intro, today);
    }

    public static Day1Note Day1Report(Day1ReportRequest r, DateOnly today)
    {
        var errors = new Errors();
        string Item(string code, string name)
        {
            var value = r.Items?.GetValueOrDefault(code)?.Trim();
            if (value is not null && ItemStates.Contains(value)) return value;
            errors.Add($"items.{code}", $"เลือกว่าได้{name}แล้วหรือยัง");
            return "";
        }
        var items = new Day1Items(Item("notebook", "โน้ตบุ๊ก"), Item("email", "อีเมลและระบบ"), Item("card", "บัตรพนักงาน"), Item("desk", "โต๊ะทำงาน"));
        if (r.Feeling is not (>= 1 and <= 4)) errors.Add("feeling", "เลือกความรู้สึกของวันแรก");
        var note = Clean(r.Note);
        if (note.Length > 300) errors.Add("note", "เล่าเพิ่มได้ไม่เกิน 300 ตัวอักษร");
        errors.ThrowIfAny();
        return new Day1Note(items, r.Feeling!.Value, note.Length == 0 ? null : note, today);
    }

    public static AskNote AskManager(AskManagerRequest r, DateOnly today)
    {
        var errors = new Errors();
        var questions = Enumerable.Range(0, 3).Select(i => Clean(r.Questions?.ElementAtOrDefault(i))).ToList();
        for (var i = 0; i < 3; i++)
            if (questions[i].Length is < 10 or > 200) errors.Add($"questions[{i}]", "เขียนคำถาม 10–200 ตัวอักษร");
        errors.ThrowIfAny();
        return new AskNote(questions, today);
    }

    public static MeetNote MeetThree(MeetThreeRequest r, DateOnly today)
    {
        var errors = new Errors();
        var people = Enumerable.Range(0, 3).Select(i =>
        {
            var p = r.People?.ElementAtOrDefault(i);
            return new KnownPerson(Clean(p?.Name), Clean(p?.Topic));
        }).ToList();
        for (var i = 0; i < 3; i++)
        {
            var name = people[i].Name;
            if (name.Length is < 2 or > 50) errors.Add($"people[{i}].name", "ชื่อ 2–50 ตัวอักษร");
            else if (people.Take(i).Any(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)))
                errors.Add($"people[{i}].name", "ชื่อซ้ำกับคนก่อนหน้า");
            if (people[i].Topic.Length is < 5 or > 100) errors.Add($"people[{i}].topic", "เรื่องที่ถามได้ 5–100 ตัวอักษร");
        }
        errors.ThrowIfAny();
        return new MeetNote(people, today);
    }

    private static string Clean(string? s) => s?.Trim() ?? "";

    private sealed class Errors
    {
        private readonly Dictionary<string, string[]> items = [];
        public void Add(string field, string message) => items[field] = [message];
        public void ThrowIfAny()
        {
            if (items.Count > 0)
                throw new AppException(StatusCodes.Status400BadRequest, "VALIDATION", "ข้อมูลไม่ถูกต้อง") { Errors = items };
        }
    }
}
