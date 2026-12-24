using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Backend.Data.Seed;
using Backend.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend.Tests;

// SPEC ข้อ 14.2 Phase 7: ตารางเดือนแรก รวมเรื่องที่ตกลงใน docs/decisions.md (Phase 7)
public class Phase7ScheduleTests(ApiFactory factory) : ApiTestBase(factory)
{
    private static async Task AdvanceAsync(string date, HttpClient client) =>
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync("/api/demo/advance", new { date })).StatusCode);

    private static async Task<JsonElement> ScheduleAsync(HttpClient client)
    {
        var response = await client.GetAsync("/api/me/schedule");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static Task<HttpResponseMessage> TickAsync(HttpClient client, Guid itemId, bool done) =>
        client.PutAsJsonAsync($"/api/me/schedule/{itemId}", new { done });

    private static async Task<string?> CodeAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).TryGetProperty("code", out var c) ? c.GetString() : null;

    private Task<Guid> FirstItemIdAsync(string externalId) => Factory.WithDbAsync(db =>
        db.ScheduleItems.Where(s => db.NewHires.Any(n => n.Id == s.NewHireId && n.ManpowerExternalId == externalId))
            .OrderBy(s => s.Date).ThenBy(s => s.StartTime).Select(s => s.Id).FirstAsync());

    [Fact(DisplayName = "18 ม.ค. ปาล์มเห็นรายการวันนี้ 7 รายการ 19 ม.ค. เห็น 2 รายการ")]
    public async Task TodayItems()
    {
        var palm = await Factory.LoginAsync(SeedIds.PalmUser);

        await AdvanceAsync("2027-01-18", palm);
        var day1 = await ScheduleAsync(palm);
        Assert.Equal(7, day1.GetProperty("todayItems").GetArrayLength());
        Assert.Equal("08:30:00", day1.GetProperty("todayItems")[0].GetProperty("startTime").GetString());
        Assert.Equal("09:00:00", day1.GetProperty("todayItems")[0].GetProperty("endTime").GetString());
        Assert.True(day1.GetProperty("todayItems").EnumerateArray().All(i => i.GetProperty("canTick").GetBoolean()));

        await AdvanceAsync("2027-01-19", palm);
        var day2 = await ScheduleAsync(palm);
        Assert.Equal(2, day2.GetProperty("todayItems").GetArrayLength());
        Assert.Equal("2027-01-20", day2.GetProperty("nextItem").GetProperty("date").GetString());
    }

    [Fact(DisplayName = "ก่อนเริ่มงาน: ไม่มีรายการวันนี้ รายการถัดไปคือ 08:30 วันแรก ติ๊กได้ 409 SCHEDULE_NOT_DUE")]
    public async Task BeforeStart()
    {
        var palm = await Factory.LoginAsync(SeedIds.PalmUser);
        var s = await ScheduleAsync(palm);

        Assert.False(s.GetProperty("isFinished").GetBoolean());
        Assert.Equal(JsonValueKind.Null, s.GetProperty("summary").ValueKind);
        Assert.Equal(0, s.GetProperty("todayItems").GetArrayLength());
        var next = s.GetProperty("nextItem");
        Assert.Equal("2027-01-18", next.GetProperty("date").GetString());
        Assert.Equal("08:30:00", next.GetProperty("startTime").GetString());
        Assert.Equal("ล็อบบี้ ชั้น 1", next.GetProperty("place").GetString());

        var response = await TickAsync(palm, await FirstItemIdAsync("NH-1001"), true);
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("SCHEDULE_NOT_DUE", await CodeAsync(response));
    }

    [Fact(DisplayName = "วันแรกกลุ่มเดียว วันที่ 2–5 แยกรายวัน 4 กลุ่ม สัปดาห์ที่ 2–4 รวมเป็นรายสัปดาห์ ครบทุกรายการ")]
    public async Task Groups()
    {
        var palm = await Factory.LoginAsync(SeedIds.PalmUser);
        var groups = (await ScheduleAsync(palm)).GetProperty("groups").EnumerateArray().ToList();
        var total = await Factory.WithDbAsync(db => db.ScheduleItems.CountAsync(s => db.NewHires.Any(n => n.Id == s.NewHireId && n.ManpowerExternalId == "NH-1001")));

        Assert.Equal(["first_day", "day", "day", "day", "day", "week", "week", "week"], groups.Select(g => g.GetProperty("kind").GetString()));
        Assert.Equal(7, groups[0].GetProperty("items").GetArrayLength());
        Assert.Equal(["2027-01-19", "2027-01-20", "2027-01-21", "2027-01-22"], groups.Skip(1).Take(4).Select(g => g.GetProperty("from").GetString()));
        var weeks = groups.Skip(5).ToList();
        Assert.Equal([2, 3, 4], weeks.Select(g => g.GetProperty("weekNo").GetInt32()));
        Assert.Equal("2027-01-25", weeks[0].GetProperty("from").GetString());
        Assert.Equal("2027-01-29", weeks[0].GetProperty("to").GetString());
        Assert.Equal("2027-02-12", weeks[2].GetProperty("to").GetString());
        Assert.Equal(total, groups.Sum(g => g.GetProperty("items").GetArrayLength()));
        Assert.DoesNotContain(groups, g => g.GetProperty("isToday").GetBoolean());
    }

    [Fact(DisplayName = "12 ก.พ. (WD 20) ยังเป็นตาราง 15 ก.พ. isFinished เป็น true และมีสรุปเดือนแรก")]
    public async Task FinishedAfterWd20()
    {
        var palm = await Factory.LoginAsync(SeedIds.PalmUser);
        await AdvanceAsync("2027-02-12", palm);
        var last = await ScheduleAsync(palm);
        Assert.False(last.GetProperty("isFinished").GetBoolean());
        Assert.True(last.GetProperty("groups")[7].GetProperty("isToday").GetBoolean());

        await AdvanceAsync("2027-02-15", palm);
        var s = await ScheduleAsync(palm);
        var total = await Factory.WithDbAsync(db => db.ScheduleItems.CountAsync(x => db.NewHires.Any(n => n.Id == x.NewHireId && n.ManpowerExternalId == "NH-1001")));
        Assert.True(s.GetProperty("isFinished").GetBoolean());
        var summary = s.GetProperty("summary");
        Assert.Equal(0, summary.GetProperty("tickedCount").GetInt32());
        Assert.Equal(total, summary.GetProperty("totalCount").GetInt32());
        Assert.Equal(0, summary.GetProperty("feedbackCount").GetInt32());
        Assert.Equal(0, summary.GetProperty("knownPeople").GetArrayLength());
    }

    [Fact(DisplayName = "นัทเห็นสรุปตั้งแต่ 13 ม.ค. ติ๊กครบทุกรายการ ฟีดแบ็กนับเฉพาะรอบในเดือนแรก ติ๊กได้ 409 SCHEDULE_CLOSED")]
    public async Task NatSummary()
    {
        var nat = await Factory.LoginAsync(SeedIds.NatUser);
        var s = await ScheduleAsync(nat);
        var natHire = await Factory.NewHireAsync("NH-0987");
        var (total, lastDay) = await Factory.WithDbAsync(async db =>
        {
            var items = await db.ScheduleItems.Where(x => x.NewHireId == natHire.Id).ToListAsync();
            return (items.Count, items.Max(x => x.Date));
        });
        var feedbacks = await Factory.WithDbAsync(db =>
            db.CheckInPeriods.CountAsync(p => p.NewHireId == natHire.Id && p.DueOn <= lastDay && p.Feedback != null));

        Assert.True(s.GetProperty("isFinished").GetBoolean());
        var summary = s.GetProperty("summary");
        Assert.Equal(total, summary.GetProperty("tickedCount").GetInt32());
        Assert.Equal(total, summary.GetProperty("totalCount").GetInt32());
        Assert.Equal(feedbacks, summary.GetProperty("feedbackCount").GetInt32());
        Assert.True(feedbacks >= 1);
        Assert.DoesNotContain(s.GetProperty("groups").EnumerateArray().SelectMany(g => g.GetProperty("items").EnumerateArray()),
            i => i.GetProperty("canTick").GetBoolean());

        var response = await TickAsync(nat, await FirstItemIdAsync("NH-0987"), false);
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("SCHEDULE_CLOSED", await CodeAsync(response));
    }

    [Fact(DisplayName = "สรุปเดือนแรกแสดงคนที่รู้จักจากภารกิจ meet_three")]
    public async Task KnownPeopleInSummary()
    {
        var natHire = await Factory.NewHireAsync("NH-0987");
        await Factory.WithDbAsync(async db =>
        {
            db.MissionSubmissions.Add(new MissionSubmission
            {
                Id = Guid.CreateVersion7(), NewHireId = natHire.Id, MissionCode = "meet_three", SubmittedOn = new(2026, 10, 21),
                Payload = """{"people":[{"name":"ต้นข้าว","topic":"ถามเรื่องระบบทดสอบได้"},{"name":"ใบเตย","topic":"ถามเรื่องลางานได้"}]}""",
            });
            await db.SaveChangesAsync();
        });

        var nat = await Factory.LoginAsync(SeedIds.NatUser);
        var known = (await ScheduleAsync(nat)).GetProperty("summary").GetProperty("knownPeople").EnumerateArray().ToList();
        Assert.Equal(["ต้นข้าว", "ใบเตย"], known.Select(p => p.GetProperty("name").GetString()));
    }

    [Fact(DisplayName = "ติ๊กแล้วเอาออกได้ ติ๊กซ้ำไม่เปลี่ยนวันที่เดิม เริ่มเดโมใหม่แล้วการติ๊กหาย")]
    public async Task TickAndUntick()
    {
        var palm = await Factory.LoginAsync(SeedIds.PalmUser);
        await AdvanceAsync("2027-01-18", palm);
        var id = await FirstItemIdAsync("NH-1001");

        var ticked = await TickAsync(palm, id, true);
        Assert.Equal(HttpStatusCode.OK, ticked.StatusCode);
        Assert.True((await ticked.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("done").GetBoolean());

        await AdvanceAsync("2027-01-19", palm);
        Assert.Equal(HttpStatusCode.OK, (await TickAsync(palm, id, true)).StatusCode);
        Assert.Equal(new DateOnly(2027, 1, 18), await Factory.WithDbAsync(db => db.ScheduleItems.Where(s => s.Id == id).Select(s => s.DoneOn).SingleAsync()));

        var unticked = await TickAsync(palm, id, false);
        Assert.False((await unticked.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("done").GetBoolean());
        Assert.Null(await Factory.WithDbAsync(db => db.ScheduleItems.Where(s => s.Id == id).Select(s => s.DoneOn).SingleAsync()));

        Assert.Equal(HttpStatusCode.OK, (await TickAsync(palm, id, true)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await palm.PostAsync("/api/demo/reset", null)).StatusCode);
        Assert.Null(await Factory.WithDbAsync(db => db.ScheduleItems.Where(s => db.NewHires.Any(n => n.Id == s.NewHireId && n.ManpowerExternalId == "NH-1001")).Select(s => s.DoneOn).MaxAsync()));
    }

    [Fact(DisplayName = "ไม่ส่ง done ได้ 400 title ภาษาไทย บอกช่อง Done")]
    public async Task DoneRequired()
    {
        var palm = await Factory.LoginAsync(SeedIds.PalmUser);
        await AdvanceAsync("2027-01-18", palm);
        var response = await palm.PutAsJsonAsync($"/api/me/schedule/{await FirstItemIdAsync("NH-1001")}", new { });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("ข้อมูลไม่ถูกต้อง", body.GetProperty("title").GetString());
        // ช่องที่ .NET ตรวจ [Required] เองใช้ชื่อตาม record (Done) เหมือนเทสต์ใน LabelsAndValidationTests
        Assert.True(body.GetProperty("errors").TryGetProperty("Done", out _));
    }

    [Fact(DisplayName = "ปาล์มติ๊กรายการของนัทได้ 404 และรายการของนัทไม่เปลี่ยน")]
    public async Task OthersItem()
    {
        var palm = await Factory.LoginAsync(SeedIds.PalmUser);
        await AdvanceAsync("2027-01-18", palm);
        var natItem = await FirstItemIdAsync("NH-0987");

        var response = await TickAsync(palm, natItem, false);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.NotNull(await Factory.WithDbAsync(db => db.ScheduleItems.Where(s => s.Id == natItem).Select(s => s.DoneOn).SingleAsync()));
    }

    [Fact(DisplayName = "HR หัวหน้า และฝ่าย เรียกตารางเดือนแรกได้ 403")]
    public async Task OtherRoles()
    {
        var id = await FirstItemIdAsync("NH-1001");
        foreach (var user in new[] { SeedIds.Prae, SeedIds.Ake, SeedIds.Kong })
        {
            var client = await Factory.LoginAsync(user);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/me/schedule")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await TickAsync(client, id, true)).StatusCode);
        }
    }
}
