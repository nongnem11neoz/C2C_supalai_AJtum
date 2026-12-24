using System.Text.Json;
using Backend.Common;
using Backend.Data;
using Backend.DTOs.Missions;
using Backend.DTOs.People;
using Backend.Models;
using Backend.Rules;
using Backend.Services.Alerts;
using Backend.Services.NewHires;
using Backend.Services.People;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Backend.Services.Missions;

/// <summary>
/// ภารกิจและตั๋ว (F7 ส่วนแรก SPEC ข้อ 8.8) ส่งภารกิจครั้งแรกได้ตั๋ว 1 ใบ ได้เพราะส่ง ไม่เกี่ยวกับว่าตอบอะไร
/// คำตอบเก็บเป็น JSON ใน MissionSubmission.Payload ใครเห็นอะไรกรองที่นี่ ไม่ใช่แค่ซ่อนในหน้าเว็บ
/// </summary>
public sealed class MissionService(
    AppDbContext db, NewHireAccess access, CurrentUser current, IClock clock, WorkdayCalendar cal,
    IAlertEvaluator alerts, IOptions<JsonOptions> json, PrizeService prizes)
{
    // Payload เก็บแบบ camelCase (meet_three ต้องเป็น people[{name, topic}] ให้ KnownPeopleReader อ่านได้)
    private static readonly JsonSerializerOptions PayloadJson = JsonSerializerOptions.Web;

    public async Task<MissionsResponse> MineAsync()
    {
        var n = await access.MineAsync(q => q.AsNoTracking());
        var submissions = await SubmissionsAsync(n.Id);
        return new MissionsResponse(await TicketsLeftAsync(n.Id),
            MissionCatalog.All.Select(m => View(m.Code, m.Title, n.StartDate, submissions.GetValueOrDefault(m.Code))).ToList(),
            await prizes.SegmentsAsync(), await prizes.MyCouponsAsync(n.Id));
    }

    /// <summary>
    /// ส่งภารกิจ ตรวจตามลำดับ: รหัสไม่รู้จัก 404, ยังไม่เปิด 409 MISSION_LOCKED, ส่งแล้ว 409 MISSION_DONE, ข้อมูลผิด 400 รายช่อง
    /// บันทึกคำตอบและออกตั๋วใน transaction เดียว กดพร้อมกันแล้วชน unique index (NewHireId, MissionCode) จึงได้ตั๋วใบเดียว
    /// </summary>
    public async Task<MissionSubmitResponse> SubmitAsync(string code, JsonElement body)
    {
        var title = MissionCatalog.All.FirstOrDefault(m => m.Code == code).Title ?? throw AppErrors.NotFound();
        var n = await access.MineAsync();
        var today = clock.Today;
        if (MissionCatalog.OpensOn(code, n.StartDate, cal) is { } opensOn && today < opensOn)
            throw new AppException(StatusCodes.Status409Conflict, "MISSION_LOCKED", "ภารกิจนี้ยังไม่เปิด");
        if (await db.MissionSubmissions.AnyAsync(s => s.NewHireId == n.Id && s.MissionCode == code)) throw Done();

        object note = code switch
        {
            MissionCatalog.Hello => MissionValidator.Hello(Read<HelloRequest>(body), today),
            MissionCatalog.Day1Report => MissionValidator.Day1Report(Read<Day1ReportRequest>(body), today),
            MissionCatalog.AskManager => MissionValidator.AskManager(Read<AskManagerRequest>(body), today),
            _ => MissionValidator.MeetThree(Read<MeetThreeRequest>(body), today),
        };
        var nickname = (note as HelloNote)?.Nickname;

        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            var submission = new MissionSubmission
            {
                Id = Guid.CreateVersion7(), NewHireId = n.Id, MissionCode = code, SubmittedOn = today, Payload = ToPayload(note),
            };
            db.MissionSubmissions.Add(submission);
            db.Tickets.Add(new Ticket { Id = Guid.CreateVersion7(), NewHireId = n.Id, MissionCode = code, EarnedOn = today });
            if (nickname is not null) await UseNicknameAsync(n, nickname);
            try { await db.SaveChangesAsync(); }
            catch (DbUpdateException e) when (AppErrors.IsUniqueViolation(e)) { throw Done(); }
            await tx.CommitAsync();

            // หัวข้อแจ้งเตือนที่เปิดอยู่มีชื่อของพนักงานใหม่ คิดใหม่ให้ใช้ชื่อเล่น (decisions Phase 8 ข้อ 15)
            if (nickname is not null) await alerts.EvaluateAsync(n.Id);
            return new MissionSubmitResponse(View(code, title, n.StartDate, submission), await TicketsLeftAsync(n.Id));
        }
    }

    /// <summary>
    /// สิ่งที่พนักงานใหม่ส่งมา เท่าที่บทบาทนั้นเห็นได้ (SPEC ข้อ 6.2) หัวหน้าทีมอื่นได้ 404 จาก NewHireAccess
    /// หัวหน้าได้ DTO ที่ไม่มีช่องรายงานวันแรกและตั๋วเลย จึงไม่รู้แม้แต่ว่าส่งรายงานวันแรกแล้วหรือยัง
    /// </summary>
    public async Task<object> NotesAsync(Guid newHireId)
    {
        var n = await access.GetAsync(newHireId, q => q.AsNoTracking());
        var s = await SubmissionsAsync(n.Id, current.IsHr
            ? [MissionCatalog.Hello, MissionCatalog.Day1Report, MissionCatalog.AskManager]
            : [MissionCatalog.Hello, MissionCatalog.AskManager]);
        var hello = Parse<HelloNote>(s.GetValueOrDefault(MissionCatalog.Hello));
        var ask = Parse<AskNote>(s.GetValueOrDefault(MissionCatalog.AskManager));
        if (!current.IsHr) return new ManagerMissionNotes(n.DisplayName, hello, ask);
        var tickets = await db.Tickets.CountAsync(t => t.NewHireId == n.Id);
        return new HrMissionNotes(n.DisplayName, hello, Parse<Day1Note>(s.GetValueOrDefault(MissionCatalog.Day1Report)), ask, tickets);
    }

    /// <summary>ชื่อเล่นใช้แทนชื่อจริงทุกหน้า หัวข้อเรื่อง "ไม่มีคนให้ถาม" ที่ยังเปิดอยู่เก็บชื่อไว้ในข้อความ จึงเขียนใหม่ด้วย</summary>
    private async Task UseNicknameAsync(NewHire n, string nickname)
    {
        n.Nickname = nickname;
        var asks = await db.Alerts.Where(a => a.NewHireId == n.Id && a.Type == AlertType.NoOneToAsk && a.ResolvedOn == null).ToListAsync();
        var topics = await db.HelpTopics.AsNoTracking().ToDictionaryAsync(t => t.Id, t => t.Title);
        foreach (var a in asks)
        {
            if (a.HelpTopicId is { } id && topics.TryGetValue(id, out var topic)) a.Title = PeopleRules.NoOneToAskTitle(nickname, topic);
            a.Suggestion = PeopleRules.NoOneToAskSuggestion(nickname);
        }
    }

    private MissionView View(string code, string title, DateOnly start, MissionSubmission? s)
    {
        var opensOn = MissionCatalog.OpensOn(code, start, cal);
        var state = s is not null ? "done" : opensOn is { } d && clock.Today < d ? "locked" : "open";
        return new MissionView(code, title, state, opensOn, s?.SubmittedOn,
            code == MissionCatalog.Hello ? Parse<HelloNote>(s) : null,
            code == MissionCatalog.Day1Report ? Parse<Day1Note>(s) : null,
            code == MissionCatalog.AskManager ? Parse<AskNote>(s) : null,
            code == MissionCatalog.MeetThree ? Parse<MeetNote>(s) : null);
    }

    private async Task<Dictionary<string, MissionSubmission>> SubmissionsAsync(Guid newHireId, string[]? codes = null) =>
        await db.MissionSubmissions.AsNoTracking()
            .Where(s => s.NewHireId == newHireId && (codes == null || codes.Contains(s.MissionCode)))
            .ToDictionaryAsync(s => s.MissionCode);

    private Task<int> TicketsLeftAsync(Guid newHireId) => db.Tickets.CountAsync(t => t.NewHireId == newHireId && t.SpentOn == null);

    /// <summary>อ่าน body ตามภารกิจ ใช้ตั้งค่า JSON เดียวกับทั้งระบบ ชนิดข้อมูลผิด (เช่น feeling เป็นข้อความ) ตอบ 400</summary>
    private T Read<T>(JsonElement body)
    {
        try { return body.Deserialize<T>(json.Value.JsonSerializerOptions) ?? throw new JsonException(); }
        catch (JsonException) { throw AppException.Field("body", "รูปแบบข้อมูลไม่ถูกต้อง"); }
    }

    /// <summary>เก็บเฉพาะคำตอบ ไม่เก็บวันที่ซ้ำ (วันที่อยู่ใน SubmittedOn) meet_three ได้ { people: [{ name, topic }] }</summary>
    private static string ToPayload(object note) => note switch
    {
        HelloNote h => JsonSerializer.Serialize(new { h.Nickname, h.Intro }, PayloadJson),
        Day1Note d => JsonSerializer.Serialize(new { d.Items, d.Feeling, d.Note }, PayloadJson),
        AskNote a => JsonSerializer.Serialize(new { a.Questions }, PayloadJson),
        MeetNote m => JsonSerializer.Serialize(new { m.People }, PayloadJson),
        _ => throw new ArgumentOutOfRangeException(nameof(note)),
    };

    /// <summary>อ่านคำตอบที่เก็บไว้กลับเป็น DTO ถ้ารูปแบบเสียให้หน้ายังเปิดได้ แค่ไม่แสดงคำตอบนั้น</summary>
    private static T? Parse<T>(MissionSubmission? s) where T : class
    {
        if (s is null) return null;
        try
        {
            using var doc = JsonDocument.Parse(s.Payload);
            var root = doc.RootElement;
            string? Str(string name) => root.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
            object? result = typeof(T).Name switch
            {
                nameof(HelloNote) => new HelloNote(Str("nickname"), Str("intro") ?? "", s.SubmittedOn),
                nameof(Day1Note) => new Day1Note(root.GetProperty("items").Deserialize<Day1Items>(PayloadJson)!,
                    root.GetProperty("feeling").GetInt32(), Str("note"), s.SubmittedOn),
                nameof(AskNote) => new AskNote(root.GetProperty("questions").Deserialize<List<string>>(PayloadJson)!, s.SubmittedOn),
                nameof(MeetNote) => new MeetNote(root.GetProperty("people").Deserialize<List<KnownPerson>>(PayloadJson)!, s.SubmittedOn),
                _ => null,
            };
            return result as T;
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException) { return null; }
    }

    private static AppException Done() => new(StatusCodes.Status409Conflict, "MISSION_DONE", "ส่งภารกิจนี้ไปแล้ว");
}
