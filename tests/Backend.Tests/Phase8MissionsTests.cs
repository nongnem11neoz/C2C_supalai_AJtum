using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Backend.Data.Seed;
using Microsoft.EntityFrameworkCore;

namespace Backend.Tests;

// SPEC ข้อ 14.2 Phase 8: ภารกิจและตั๋ว รวมเรื่องที่ตกลงใน docs/decisions.md (Phase 8)
public class Phase8MissionsTests(ApiFactory factory) : ApiTestBase(factory)
{
    private const string SecretNote = "วันแรกตื่นเต้นมาก ข้อความนี้ HR เห็นคนเดียว 777";

    private static readonly object Hello = new { intro = "สวัสดีครับ ชอบเขียนหน้าเว็บให้ใช้ง่าย" };

    private static object Day1(int feeling, string? note = null) => new
    {
        items = new { notebook = "ready", email = "late", card = "missing", desk = "ready" }, feeling, note,
    };

    private static readonly object Ask = new
    {
        questions = new[] { "งานชิ้นแรกต้องเสร็จเมื่อไร", "ส่งโค้ดให้ใครตรวจบ้าง", "ประชุมทีมวันไหนบ้างครับ" },
    };

    private static readonly object Meet = new
    {
        people = new[]
        {
            new { name = "มิ้นท์", topic = "ถามเรื่องโค้ดหน้าเว็บ" },
            new { name = "บอส", topic = "ถามเรื่องเครื่องมือทดสอบ" },
            new { name = "จูน", topic = "ถามเรื่องงานออกแบบ" },
        },
    };

    private static async Task AdvanceAsync(HttpClient client, string date) =>
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync("/api/demo/advance", new { date })).StatusCode);

    private static Task<HttpResponseMessage> SubmitAsync(HttpClient client, string code, object body) =>
        client.PostAsJsonAsync($"/api/me/missions/{code}", body);

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage response) => await response.Content.ReadFromJsonAsync<JsonElement>();

    private static async Task<string?> CodeAsync(HttpResponseMessage response) =>
        (await JsonAsync(response)).TryGetProperty("code", out var c) ? c.GetString() : null;

    private static async Task<List<JsonElement>> MissionsAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<JsonElement>("/api/me/missions")).GetProperty("missions").EnumerateArray().ToList();

    private async Task<Guid> PalmIdAsync() => (await Factory.NewHireAsync("NH-1001")).Id;

    [Fact(DisplayName = "13 ม.ค. ปาล์มทำได้แค่แนะนำตัว อีก 3 อย่างเปิด 18, 19 และ 21 ม.ค.")]
    public async Task PalmOpenDates()
    {
        var palm = await Factory.LoginAsync(SeedIds.PalmUser);
        var missions = await MissionsAsync(palm);

        Assert.Equal(["hello", "day1_report", "ask_manager", "meet_three"], missions.Select(m => m.GetProperty("code").GetString()));
        Assert.Equal(["open", "locked", "locked", "locked"], missions.Select(m => m.GetProperty("state").GetString()));
        Assert.Equal([null, "2027-01-18", "2027-01-19", "2027-01-21"], missions.Select(m => m.GetProperty("opensOn").GetString()));
    }

    [Fact(DisplayName = "ส่งแล้วได้ตั๋ว 1 ใบ ส่งซ้ำได้ 409 MISSION_DONE ยังไม่เปิดได้ 409 MISSION_LOCKED")]
    public async Task SubmitOnce()
    {
        var palm = await Factory.LoginAsync(SeedIds.PalmUser);

        var first = await SubmitAsync(palm, "hello", Hello);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        var body = await JsonAsync(first);
        Assert.Equal(1, body.GetProperty("ticketsLeft").GetInt32());
        Assert.Equal("done", body.GetProperty("mission").GetProperty("state").GetString());

        var again = await SubmitAsync(palm, "hello", Hello);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Equal("MISSION_DONE", await CodeAsync(again));

        var locked = await SubmitAsync(palm, "day1_report", Day1(3));
        Assert.Equal(HttpStatusCode.Conflict, locked.StatusCode);
        Assert.Equal("MISSION_LOCKED", await CodeAsync(locked));

        Assert.Equal(1, (await palm.GetFromJsonAsync<JsonElement>("/api/me/missions")).GetProperty("ticketsLeft").GetInt32());
        Assert.Equal(HttpStatusCode.NotFound, (await SubmitAsync(palm, "spin", Hello)).StatusCode);
    }

    [Fact(DisplayName = "ส่งภารกิจเดียวกันพร้อมกัน 2 ครั้งได้ตั๋วใบเดียว อีกครั้ง 409")]
    public async Task ConcurrentSubmit()
    {
        var a = await Factory.LoginAsync(SeedIds.PalmUser);
        var b = await Factory.LoginAsync(SeedIds.PalmUser);

        var results = await Task.WhenAll(SubmitAsync(a, "hello", Hello), SubmitAsync(b, "hello", Hello));

        Assert.Single(results, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Single(results, r => r.StatusCode == HttpStatusCode.Conflict);
        var palmId = await PalmIdAsync();
        Assert.Equal(1, await Factory.WithDbAsync(db => db.Tickets.CountAsync(t => t.NewHireId == palmId)));
        Assert.Equal(1, await Factory.WithDbAsync(db => db.MissionSubmissions.CountAsync(s => s.NewHireId == palmId)));
    }

    [Fact(DisplayName = "ความรู้สึก 1 กับ 4 ได้ตั๋วเท่ากัน")]
    public async Task FeelingDoesNotMatter()
    {
        var palm = await Factory.LoginAsync(SeedIds.PalmUser);
        var nat = await Factory.LoginAsync(SeedIds.NatUser);
        await AdvanceAsync(palm, "2027-01-18");

        var bad = await JsonAsync(await SubmitAsync(palm, "day1_report", Day1(1)));
        var great = await JsonAsync(await SubmitAsync(nat, "day1_report", Day1(4)));

        Assert.Equal(1, bad.GetProperty("ticketsLeft").GetInt32());
        Assert.Equal(bad.GetProperty("ticketsLeft").GetInt32(), great.GetProperty("ticketsLeft").GetInt32());
    }

    [Fact(DisplayName = "หัวหน้าขอ mission-notes ไม่มีรายงานวันแรก คนที่รู้จัก และตั๋ว คำตอบเหมือนเดิมทุกไบต์ก่อนและหลังปาล์มส่งรายงานวันแรก")]
    public async Task ManagerCannotSeeDay1()
    {
        var palm = await Factory.LoginAsync(SeedIds.PalmUser);
        var ake = await Factory.LoginAsync(SeedIds.Ake);
        var id = await PalmIdAsync();
        await AdvanceAsync(palm, "2027-01-21");
        Assert.Equal(HttpStatusCode.OK, (await SubmitAsync(palm, "hello", Hello)).StatusCode);

        var before = await ake.GetStringAsync($"/api/new-hires/{id}/mission-notes");
        Assert.Equal(HttpStatusCode.OK, (await SubmitAsync(palm, "day1_report", Day1(2, SecretNote))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SubmitAsync(palm, "meet_three", Meet)).StatusCode);
        var after = await ake.GetStringAsync($"/api/new-hires/{id}/mission-notes");

        Assert.Equal(before, after);
        Assert.DoesNotContain("day1", after, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("feeling", after, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("ticket", after, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("people", after, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(SecretNote, after);
        var notes = JsonDocument.Parse(after).RootElement;
        Assert.Equal("สวัสดีครับ ชอบเขียนหน้าเว็บให้ใช้ง่าย", notes.GetProperty("hello").GetProperty("intro").GetString());

        // ทุกหน้าที่เอกเปิดได้ต้องไม่มีข้อความในรายงานวันแรก
        foreach (var path in new[] { "/api/new-hires", $"/api/new-hires/{id}", $"/api/new-hires/{id}/progress", "/api/alerts" })
            Assert.DoesNotContain(SecretNote, await ake.GetStringAsync(path));
    }

    [Fact(DisplayName = "แพรเห็นแนะนำตัว รายงานวันแรก และจำนวนตั๋ว แต่ไม่เห็นคนที่รู้จัก 3 คน")]
    public async Task HrSeesDay1NotMeetThree()
    {
        var palm = await Factory.LoginAsync(SeedIds.PalmUser);
        var prae = await Factory.LoginAsync(SeedIds.Prae);
        var id = await PalmIdAsync();
        await AdvanceAsync(palm, "2027-01-21");
        foreach (var (code, body) in new[] { ("hello", Hello), ("day1_report", Day1(2, SecretNote)), ("meet_three", Meet) })
            Assert.Equal(HttpStatusCode.OK, (await SubmitAsync(palm, code, body)).StatusCode);

        var raw = await prae.GetStringAsync($"/api/new-hires/{id}/mission-notes");
        var notes = JsonDocument.Parse(raw).RootElement;
        Assert.Equal(SecretNote, notes.GetProperty("day1Report").GetProperty("note").GetString());
        Assert.Equal(2, notes.GetProperty("day1Report").GetProperty("feeling").GetInt32());
        Assert.Equal("missing", notes.GetProperty("day1Report").GetProperty("items").GetProperty("card").GetString());
        Assert.Equal(3, notes.GetProperty("ticketCount").GetInt32());
        Assert.Equal(JsonValueKind.Null, notes.GetProperty("askManager").ValueKind);
        Assert.DoesNotContain("people", raw, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("ถามเรื่องเครื่องมือทดสอบ", raw);
    }

    [Fact(DisplayName = "meet_three เก็บเป็น people[{name, topic}] หน้าเรื่องนี้ถามใครอ่านได้")]
    public async Task MeetThreeShowsInPeople()
    {
        var palm = await Factory.LoginAsync(SeedIds.PalmUser);
        await AdvanceAsync(palm, "2027-01-21");
        Assert.Equal(HttpStatusCode.OK, (await SubmitAsync(palm, "meet_three", new
        {
            people = new[]
            {
                new { name = "  มิ้นท์  ", topic = "ถามเรื่องโค้ดหน้าเว็บ" },
                new { name = "บอส", topic = "ถามเรื่องเครื่องมือทดสอบ" },
                new { name = "จูน", topic = "ถามเรื่องงานออกแบบ" },
            },
        })).StatusCode);

        var known = (await palm.GetFromJsonAsync<JsonElement>("/api/me/people")).GetProperty("knownPeople").EnumerateArray().ToList();
        Assert.Equal(["มิ้นท์", "บอส", "จูน"], known.Select(p => p.GetProperty("name").GetString()));
        Assert.Equal("ถามเรื่องโค้ดหน้าเว็บ", known[0].GetProperty("topic").GetString());
    }

    [Fact(DisplayName = "ข้อมูลผิดได้ 400 บอกทุกช่อง ตัดช่องว่างก่อนตรวจ และไม่ได้ตั๋ว")]
    public async Task Validation()
    {
        var palm = await Factory.LoginAsync(SeedIds.PalmUser);
        await AdvanceAsync(palm, "2027-01-21");

        async Task<JsonElement> ErrorsAsync(string code, object body)
        {
            var response = await SubmitAsync(palm, code, body);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var problem = await JsonAsync(response);
            Assert.Equal("ข้อมูลไม่ถูกต้อง", problem.GetProperty("title").GetString());
            return problem.GetProperty("errors");
        }

        var hello = await ErrorsAsync("hello", new { intro = "   สั้นไป   ", nickname = new string('ก', 21) });
        Assert.True(hello.TryGetProperty("intro", out _));
        Assert.True(hello.TryGetProperty("nickname", out _));

        var day1 = await ErrorsAsync("day1_report", new { items = new { notebook = "ready", email = "late", card = "soon" }, feeling = 5 });
        Assert.True(day1.TryGetProperty("items.card", out _));
        Assert.True(day1.TryGetProperty("items.desk", out _));
        Assert.True(day1.TryGetProperty("feeling", out _));
        Assert.False(day1.TryGetProperty("items.notebook", out _));

        var ask = await ErrorsAsync("ask_manager", new { questions = new[] { "งานชิ้นแรกต้องเสร็จเมื่อไร", "         สั้น          " } });
        Assert.Equal(["questions[1]", "questions[2]"], ask.EnumerateObject().Select(p => p.Name).Order());

        var meet = await ErrorsAsync("meet_three", new
        {
            people = new[]
            {
                new { name = "มิ้นท์", topic = "ถามเรื่องโค้ดหน้าเว็บ" },
                new { name = " มิ้นท์ ", topic = "ถามเรื่องโค้ดหน้าเว็บ" },
                new { name = "จ", topic = "สั้น" },
            },
        });
        Assert.Equal(["people[1].name", "people[2].name", "people[2].topic"], meet.EnumerateObject().Select(p => p.Name).Order());

        var wrongType = await SubmitAsync(palm, "day1_report", new { items = new { }, feeling = "4" });
        Assert.Equal(HttpStatusCode.BadRequest, wrongType.StatusCode);

        var palmId = await PalmIdAsync();
        Assert.Equal(0, await Factory.WithDbAsync(db => db.Tickets.CountAsync(t => t.NewHireId == palmId)));
    }

    [Fact(DisplayName = "ชื่อเล่นใช้แทนชื่อจริงทุกที่ รวมหน้า login และแจ้งเตือนที่เปิดอยู่ เริ่มเดโมใหม่แล้วกลับเป็นชื่อเดิม")]
    public async Task NicknameEverywhere()
    {
        var palm = await Factory.LoginAsync(SeedIds.PalmUser);
        var prae = await Factory.LoginAsync(SeedIds.Prae);
        var topics = (await palm.GetFromJsonAsync<JsonElement>("/api/me/people")).GetProperty("topics");
        Assert.Equal(HttpStatusCode.NoContent, (await palm.PostAsJsonAsync("/api/me/no-one-to-ask",
            new { helpTopicId = topics[7].GetProperty("id").GetGuid() })).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await SubmitAsync(palm, "hello", new { nickname = "  ปาล์มมี่  ", intro = "สวัสดีครับ ชอบเขียนหน้าเว็บ" })).StatusCode);

        Assert.Equal("ปาล์มมี่", (await palm.GetFromJsonAsync<JsonElement>("/api/me")).GetProperty("name").GetString());
        var login = await palm.GetStringAsync("/api/auth/mock-users");
        Assert.Contains("ปาล์มมี่ (พนักงานใหม่)", login);
        var list = await prae.GetFromJsonAsync<JsonElement>("/api/new-hires");
        Assert.Contains(list.EnumerateArray(), n => n.GetProperty("name").GetString() == "ปาล์มมี่");
        var alerts = await prae.GetStringAsync("/api/alerts");
        Assert.Contains("ปาล์มมี่ยังไม่มี Buddy", alerts);
        Assert.Contains("ปาล์มมี่ไม่มีคนให้ถาม", alerts);
        Assert.DoesNotContain("\"ปาล์มยัง", alerts);

        Assert.Equal(HttpStatusCode.NoContent, (await prae.PostAsync("/api/demo/reset", null)).StatusCode);
        Assert.Equal("ปาล์ม", (await palm.GetFromJsonAsync<JsonElement>("/api/me")).GetProperty("name").GetString());
        Assert.Equal(0, await Factory.WithDbAsync(db => db.MissionSubmissions.CountAsync()));
        Assert.Equal(0, await Factory.WithDbAsync(db => db.Tickets.CountAsync()));
    }

    [Fact(DisplayName = "หัวหน้าทีมอื่นขอ mission-notes ได้ 404 ฝ่ายและพนักงานใหม่ได้ 403 HR และหัวหน้าเรียก /me/missions ได้ 403")]
    public async Task Access()
    {
        var id = await PalmIdAsync();
        var pui = await Factory.LoginAsync(SeedIds.Pui);
        Assert.Equal(HttpStatusCode.NotFound, (await pui.GetAsync($"/api/new-hires/{id}/mission-notes")).StatusCode);
        foreach (var user in new[] { SeedIds.Kong, SeedIds.PalmUser, SeedIds.NatUser })
        {
            var client = await Factory.LoginAsync(user);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"/api/new-hires/{id}/mission-notes")).StatusCode);
        }
        foreach (var user in new[] { SeedIds.Prae, SeedIds.Ake })
        {
            var client = await Factory.LoginAsync(user);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/me/missions")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await SubmitAsync(client, "hello", Hello)).StatusCode);
        }
    }
}
