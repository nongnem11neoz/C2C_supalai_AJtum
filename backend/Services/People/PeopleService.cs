using System.Text.Json;
using Backend.Common;
using Backend.Data;
using Backend.DTOs.People;
using Backend.Models;
using Backend.Services.NewHires;
using Microsoft.EntityFrameworkCore;

namespace Backend.Services.People;

/// <summary>
/// หน้า "คนของคุณ" และ "เรื่องนี้ถามใคร" ของพนักงานใหม่ และปุ่ม "ไม่มีคนให้ถามเรื่องนี้"
/// ข้อความที่ส่งพร้อมปุ่มนี้ HR เห็นคนเดียว จึงอ่านได้จาก /me/people ของเจ้าของเท่านั้น
/// </summary>
public sealed class PeopleService(AppDbContext db, NewHireAccess access, IClock clock)
{
    public const string MeetThreeMission = "meet_three";

    public async Task<PeopleResponse> MineAsync()
    {
        var n = await access.MineAsync(q => q.AsNoTracking());
        var topics = await db.HelpTopics.AsNoTracking().OrderBy(t => t.SortOrder).ToListAsync();
        var userIds = topics.Select(t => t.ContactUserId).Append(n.ManagerId).Append(n.BuddyId).OfType<Guid>().Distinct().ToList();
        var users = await db.Users.AsNoTracking().Where(u => userIds.Contains(u.Id)).ToDictionaryAsync(u => u.Id);
        // เรื่องที่ส่งถึง HR ของพนักงานใหม่คนนี้คนเดียว คนอื่นกดอะไรไว้ไม่มาปน
        var asks = await db.Alerts.AsNoTracking()
            .Where(a => a.NewHireId == n.Id && a.Type == AlertType.NoOneToAsk)
            .OrderByDescending(a => a.CreatedOn).ThenByDescending(a => a.Id)
            .ToListAsync();

        var manager = ToContact(users[n.ManagerId]);
        var buddy = n.BuddyId is { } b ? ToContact(users[b], isBuddy: true) : null;

        return new PeopleResponse(manager, buddy,
            topics.Select(t =>
            {
                var contact = t.ContactType switch
                {
                    ContactType.Manager => manager,
                    ContactType.Buddy => buddy,
                    _ => t.ContactUserId is { } id ? ToContact(users[id]) : null,
                };
                var mine = asks.Where(a => a.HelpTopicId == t.Id).ToList();
                return new HelpTopicView(t.Id, t.Title, t.Hint, ContactTypeName(t.ContactType), contact,
                    ToAsk(mine.FirstOrDefault(a => a.ResolvedOn is null)),
                    ToAsk(mine.Where(a => a.ResolvedOn is not null).MaxBy(a => a.ResolvedOn)));
            }).ToList(),
            await KnownPeopleAsync(n.Id));
    }

    /// <summary>
    /// ส่งเรื่องถึง HR ถ้าหัวข้อนี้ส่งไว้แล้วและ HR ยังไม่ตอบ ไม่สร้างแถวใหม่และไม่เขียนทับข้อความเดิม
    /// ล็อกแถวพนักงานใหม่ก่อนตรวจ กดพร้อมกัน 2 ครั้งจึงได้แถวเดียว (ตาราง Alert ไม่มี unique index ของชนิดนี้)
    /// </summary>
    public async Task NoOneToAskAsync(Guid topicId, string? note)
    {
        var text = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if (text?.Length > PeopleRules.NoteMaxLength)
            throw AppException.Field("note", "ข้อความยาวได้ไม่เกิน 300 ตัวอักษร");

        var mine = await access.MineAsync(q => q.AsNoTracking());
        var topic = await db.HelpTopics.AsNoTracking().FirstOrDefaultAsync(t => t.Id == topicId) ?? throw AppErrors.NotFound();

        await using var tx = await db.Database.BeginTransactionAsync();
        await db.NewHires.FromSql($"SELECT * FROM \"NewHires\" WHERE \"Id\" = {mine.Id} FOR UPDATE").AsNoTracking().ToListAsync();
        var waiting = await db.Alerts.AnyAsync(a =>
            a.NewHireId == mine.Id && a.Type == AlertType.NoOneToAsk && a.HelpTopicId == topic.Id && a.ResolvedOn == null);
        if (waiting) return;

        db.Alerts.Add(new Alert
        {
            Id = Guid.CreateVersion7(), Type = AlertType.NoOneToAsk, NewHireId = mine.Id, RecipientRole = UserRole.Hr,
            Title = PeopleRules.NoOneToAskTitle(mine.DisplayName, topic.Title),
            Suggestion = PeopleRules.NoOneToAskSuggestion(mine.DisplayName),
            PrivateNote = text, HelpTopicId = topic.Id, CreatedOn = clock.Today,
        });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }

    /// <summary>
    /// บันทึกว่าอ่านคำตอบของ HR แล้ว เฉพาะเรื่องของตัวเองที่ HR ตอบแล้ว อย่างอื่นตอบ 404 เพื่อไม่บอกว่ามีเรื่องนั้นอยู่
    /// เรียกซ้ำได้ ไม่เปลี่ยนวันที่อ่านครั้งแรก
    /// </summary>
    public async Task MarkAnswerReadAsync(Guid askId)
    {
        var mine = await access.MineAsync(q => q.AsNoTracking());
        var ask = await db.Alerts.FirstOrDefaultAsync(a =>
            a.Id == askId && a.NewHireId == mine.Id && a.Type == AlertType.NoOneToAsk && a.ResolvedOn != null)
            ?? throw AppErrors.NotFound();
        if (ask.AnswerReadOn is not null) return;
        ask.AnswerReadOn = clock.Today;
        await db.SaveChangesAsync();
    }

    /// <summary>คนที่กรอกไว้ในภารกิจ "รู้จักคนในทีม 3 คน" (SPEC ข้อ 8.8: people แต่ละคนมี name กับ topic) ยังไม่ทำได้รายการว่าง</summary>
    private async Task<List<KnownPerson>> KnownPeopleAsync(Guid newHireId)
    {
        var payload = await db.MissionSubmissions.AsNoTracking()
            .Where(m => m.NewHireId == newHireId && m.MissionCode == MeetThreeMission)
            .Select(m => m.Payload).FirstOrDefaultAsync();
        if (payload is null) return [];
        JsonDocument doc;
        // ข้อมูลภารกิจมาจาก Phase 8 ถ้ารูปแบบผิด ให้หน้านี้ยังเปิดได้ แค่ไม่แสดงรายชื่อ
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

    private static PersonContact ToContact(User u, bool isBuddy = false) => new(u.Id, u.Name, PeopleRules.Label(u, isBuddy), u.Contact);

    private static AskView? ToAsk(Alert? a) =>
        a is null ? null : new AskView(a.Id, a.CreatedOn, a.PrivateNote, a.ResolvedOn, a.ResolutionNote, a.AnswerReadOn);

    private static string ContactTypeName(ContactType t) => t switch
    {
        ContactType.Manager => "manager",
        ContactType.Buddy => "buddy",
        _ => "user",
    };
}
