using System.Text.Json;
using Backend.Data;
using Backend.DTOs.People;
using Microsoft.EntityFrameworkCore;

namespace Backend.Services.People;

/// <summary>
/// คนที่กรอกไว้ในภารกิจ "รู้จักคนในทีม 3 คน" (SPEC ข้อ 8.8: people แต่ละคนมี name กับ topic) ยังไม่ทำได้รายการว่าง
/// ใช้ทั้งหน้า "เรื่องนี้ถามใคร" (F5) และสรุปเดือนแรก (F3)
/// </summary>
public static class KnownPeopleReader
{
    public const string MeetThreeMission = "meet_three";

    public static async Task<List<KnownPerson>> ReadAsync(AppDbContext db, Guid newHireId)
    {
        var payload = await db.MissionSubmissions.AsNoTracking()
            .Where(m => m.NewHireId == newHireId && m.MissionCode == MeetThreeMission)
            .Select(m => m.Payload).FirstOrDefaultAsync();
        if (payload is null) return [];
        JsonDocument doc;
        // ข้อมูลภารกิจมาจาก Phase 8 ถ้ารูปแบบผิด ให้หน้ายังเปิดได้ แค่ไม่แสดงรายชื่อ
        try { doc = JsonDocument.Parse(payload); } catch (JsonException) { return []; }
        using var _ = doc;
        if (!doc.RootElement.TryGetProperty("people", out var people) || people.ValueKind != JsonValueKind.Array) return [];
        return people.EnumerateArray()
            .Select(p => new KnownPerson(Text(p, "name"), Text(p, "topic")))
            .Where(p => p.Name.Length > 0)
            .ToList();
    }

    private static string Text(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString()!.Trim() : "";
}
