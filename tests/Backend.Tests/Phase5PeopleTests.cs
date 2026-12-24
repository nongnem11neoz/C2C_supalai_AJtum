using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Backend.Data.Seed;
using Backend.Models;
using Backend.Rules;
using Microsoft.EntityFrameworkCore;

namespace Backend.Tests;

// SPEC ข้อ 14.2 Phase 5: Buddy และเรื่องนี้ถามใคร รวมเรื่องที่ตกลงใน docs/decisions.md (Phase 5)
public class Phase5PeopleTests(ApiFactory factory) : ApiTestBase(factory)
{
    private const string SecretNote = "ข้อความลับถึง HR เท่านั้น 12345";

    private async Task<Guid> PalmIdAsync() => (await Factory.NewHireAsync("NH-1001")).Id;

    private static async Task<List<JsonElement>> CandidatesAsync(HttpClient client, Guid id)
    {
        var response = await client.GetAsync($"/api/new-hires/{id}/buddy-candidates");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray().ToList();
    }

    private static Task<HttpResponseMessage> SetBuddyAsync(HttpClient client, Guid id, Guid userId) =>
        client.PutAsJsonAsync($"/api/new-hires/{id}/buddy", new { userId });

    /// <summary>รับเมษาแล้วย้ายเข้าทีมเว็บ จะได้มีพนักงานใหม่ทีมเว็บคนที่ 3 ไว้ทดสอบ Buddy ที่เต็ม</summary>
    private async Task<Guid> MesaInWebTeamAsync(HttpClient hr)
    {
        var accept = await hr.PostAsync($"/api/hr/inbox/{await Factory.MesaInboxIdAsync()}/accept", null);
        var id = (await accept.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("newHireId").GetGuid();
        await Factory.WithDbAsync(async db =>
        {
            var mesa = await db.NewHires.SingleAsync(n => n.Id == id);
            mesa.TeamCode = "web";
            mesa.ManagerId = SeedIds.Ake;
            await db.SaveChangesAsync();
        });
        return id;
    }

    private Task<int> AskRowsAsync() => Factory.WithDbAsync(db => db.Alerts.CountAsync(a => a.Type == AlertType.NoOneToAsk));

    private async Task<(HttpClient Palm, List<JsonElement> Topics)> PalmTopicsAsync()
    {
        var palm = await Factory.LoginAsync(SeedIds.PalmUser);
        var people = await palm.GetFromJsonAsync<JsonElement>("/api/me/people");
        return (palm, people.GetProperty("topics").EnumerateArray().ToList());
    }

    private static Guid TopicId(List<JsonElement> topics, int index) => topics[index].GetProperty("id").GetGuid();

    [Fact(DisplayName = "คนที่เลือกเป็น Buddy ของปาล์มได้คือมิ้นท์ 0 คน บอส 1 คน ไม่มีเอกและจูน")]
    public async Task PalmCandidates()
    {
        var ake = await Factory.LoginAsync(SeedIds.Ake);

        var list = await CandidatesAsync(ake, await PalmIdAsync());

        Assert.Equal([("มิ้นท์", 0), ("บอส", 1)],
            list.Select(c => (c.GetProperty("name").GetString(), c.GetProperty("activeCount").GetInt32()))
                .OrderBy(c => c.Item2).ToList());
        Assert.All(list, c => Assert.False(c.GetProperty("isFull").GetBoolean()));
    }

    [Fact(DisplayName = "เลือกเอก จูน หรือคนที่ไม่มีในระบบได้ 400 BUDDY_INVALID")]
    public async Task InvalidBuddy()
    {
        var hr = await Factory.LoginAsync(SeedIds.Prae);
        var palmId = await PalmIdAsync();

        foreach (var userId in new[] { SeedIds.Ake, SeedIds.June, SeedIds.Kong, Guid.NewGuid() })
        {
            var response = await SetBuddyAsync(hr, palmId, userId);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal("BUDDY_INVALID", await response.CodeAsync());
        }
    }

    [Fact(DisplayName = "คนที่ดูแลครบ 2 คนแล้วได้ 409 BUDDY_FULL แต่เลือกคนเดิมซ้ำได้")]
    public async Task BuddyFull()
    {
        var hr = await Factory.LoginAsync(SeedIds.Prae);
        var palmId = await PalmIdAsync();
        var mesaId = await MesaInWebTeamAsync(hr);
        var natId = (await Factory.NewHireAsync("NH-0987")).Id;

        Assert.Equal(HttpStatusCode.NoContent, (await SetBuddyAsync(hr, palmId, SeedIds.Boss)).StatusCode);
        var full = await SetBuddyAsync(hr, mesaId, SeedIds.Boss);
        var same = await SetBuddyAsync(hr, natId, SeedIds.Boss);

        Assert.Equal(HttpStatusCode.Conflict, full.StatusCode);
        Assert.Equal("BUDDY_FULL", await full.CodeAsync());
        Assert.Equal(HttpStatusCode.NoContent, same.StatusCode);
        var boss = (await CandidatesAsync(hr, mesaId)).Single(c => c.GetProperty("name").GetString() == "บอส");
        Assert.True(boss.GetProperty("isFull").GetBoolean());
        Assert.Equal(2, boss.GetProperty("activeCount").GetInt32());
        // นับของปาล์มต้องไม่นับปาล์มเอง บอสจึงดูแลอยู่ 1 คน (นัท) และเป็น Buddy ตอนนี้
        var bossForPalm = (await CandidatesAsync(hr, palmId)).Single(c => c.GetProperty("name").GetString() == "บอส");
        Assert.Equal(1, bossForPalm.GetProperty("activeCount").GetInt32());
        Assert.True(bossForPalm.GetProperty("isCurrent").GetBoolean());
    }

    [Fact(DisplayName = "เลือกบอสให้ 2 คนพร้อมกัน ได้คนเดียว อีกคน 409 BUDDY_FULL")]
    public async Task BuddyConcurrent()
    {
        var hr = await Factory.LoginAsync(SeedIds.Prae);
        var palmId = await PalmIdAsync();
        var mesaId = await MesaInWebTeamAsync(hr);
        var hr2 = await Factory.LoginAsync(SeedIds.Prae);

        var results = await Task.WhenAll(SetBuddyAsync(hr, palmId, SeedIds.Boss), SetBuddyAsync(hr2, mesaId, SeedIds.Boss));

        Assert.Equal([HttpStatusCode.NoContent, HttpStatusCode.Conflict], results.Select(r => r.StatusCode).Order());
        var withBoss = await Factory.WithDbAsync(db => db.NewHires.CountAsync(n => n.BuddyId == SeedIds.Boss));
        Assert.Equal(2, withBoss);
    }

    [Fact(DisplayName = "เลือกมิ้นท์แล้ว งาน buddy เสร็จ ซ้อมวันแรกพร้อมเรื่อง Buddy และปาล์มเห็นชื่อกับช่องทางติดต่อ")]
    public async Task ChooseMint()
    {
        var ake = await Factory.LoginAsync(SeedIds.Ake);
        var hr = await Factory.LoginAsync(SeedIds.Prae);
        var palmId = await PalmIdAsync();

        Assert.Equal(HttpStatusCode.NoContent, (await SetBuddyAsync(ake, palmId, SeedIds.Mint)).StatusCode);

        var item = await Factory.WithDbAsync(db => db.ChecklistItems.AsNoTracking().SingleAsync(i => i.NewHireId == palmId && i.TemplateCode == "buddy"));
        Assert.Equal(ItemStatus.Done, item.Status);
        var dayOne = await hr.GetFromJsonAsync<JsonElement>($"/api/new-hires/{palmId}/day-one");
        Assert.True(dayOne.GetProperty("people").EnumerateArray().Single(p => p.GetProperty("code").GetString() == "buddy").GetProperty("ready").GetBoolean());
        var (_, topics) = await PalmTopicsAsync();
        var palm = await Factory.LoginAsync(SeedIds.PalmUser);
        var people = await palm.GetFromJsonAsync<JsonElement>("/api/me/people");
        Assert.Equal("มิ้นท์ (Buddy · Frontend Developer)", people.GetProperty("buddy").GetProperty("label").GetString());
        Assert.Equal("mint@example.com", people.GetProperty("buddy").GetProperty("contact").GetString());
        Assert.Equal("มิ้นท์", topics[1].GetProperty("contact").GetProperty("name").GetString());
    }

    [Fact(DisplayName = "หัวหน้าทีมอื่นเรียก Buddy ของปาล์มได้ 404 ฝ่ายและพนักงานใหม่ได้ 403")]
    public async Task BuddyPermissions()
    {
        var palmId = await PalmIdAsync();
        var pui = await Factory.LoginAsync(SeedIds.Pui);
        var kong = await Factory.LoginAsync(SeedIds.Kong);
        var palm = await Factory.LoginAsync(SeedIds.PalmUser);

        Assert.Equal(HttpStatusCode.NotFound, (await pui.GetAsync($"/api/new-hires/{palmId}/buddy-candidates")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SetBuddyAsync(pui, palmId, SeedIds.Mint)).StatusCode);
        foreach (var client in new[] { kong, palm })
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"/api/new-hires/{palmId}/buddy-candidates")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await SetBuddyAsync(client, palmId, SeedIds.Mint)).StatusCode);
        }
    }

    [Fact(DisplayName = "ปาล์มเห็น 8 หัวข้อ บอกชื่อคนที่ถามได้ หัวข้อ Buddy ยังไม่มี Buddy เป็นค่าว่าง")]
    public async Task PalmTopics()
    {
        var (_, topics) = await PalmTopicsAsync();

        Assert.Equal(8, topics.Count);
        string? Label(int i) => topics[i].GetProperty("contact").ValueKind == JsonValueKind.Null ? null : topics[i].GetProperty("contact").GetProperty("label").GetString();
        Assert.Equal(["เอก (หัวหน้าทีมเว็บ)", null, null, "ก้อง (ฝ่าย IT)", "นก (ฝ่ายธุรการ)", "ฝน (ฝ่ายการเงิน)", "แพร (ฝ่าย HR)", "แพร (ฝ่าย HR)"],
            Enumerable.Range(0, 8).Select(Label));
        Assert.Equal("buddy", topics[1].GetProperty("contactType").GetString());
    }

    [Fact(DisplayName = "ไม่มีคนให้ถามหัวข้อ 8: หัวข้อไม่ซ้ำคำ กดซ้ำไม่สร้างแถวและไม่เขียนทับข้อความ")]
    public async Task NoOneToAskOnce()
    {
        var (palm, topics) = await PalmTopicsAsync();
        var topic8 = TopicId(topics, 7);

        var first = await palm.PostAsJsonAsync("/api/me/no-one-to-ask", new { helpTopicId = topic8, note = "  ข้อความแรก  " });
        var again = await palm.PostAsJsonAsync("/api/me/no-one-to-ask", new { helpTopicId = topic8, note = "ข้อความที่สอง" });

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, again.StatusCode);
        var alert = await Factory.WithDbAsync(db => db.Alerts.AsNoTracking().SingleAsync(a => a.Type == AlertType.NoOneToAsk));
        Assert.Equal("ปาล์มไม่มีคนให้ถามเรื่องที่ไม่สบายใจจะคุยกับหัวหน้า", alert.Title);
        Assert.Equal("ข้อความแรก", alert.PrivateNote);
        Assert.Equal(UserRole.Hr, alert.RecipientRole);
        var people = await palm.GetFromJsonAsync<JsonElement>("/api/me/people");
        var pending = people.GetProperty("topics")[7].GetProperty("pending");
        Assert.Equal("2027-01-13", pending.GetProperty("sentOn").GetString());
        Assert.Equal("ข้อความแรก", pending.GetProperty("note").GetString());
    }

    [Fact(DisplayName = "หัวข้อธรรมดาเติมคำว่าเรื่อง และข้อความเว้นวรรคล้วนเก็บเป็นค่าว่าง")]
    public async Task NoOneToAskPlainTitle()
    {
        var (palm, topics) = await PalmTopicsAsync();

        await palm.PostAsJsonAsync("/api/me/no-one-to-ask", new { helpTopicId = TopicId(topics, 3), note = "   " });

        var alert = await Factory.WithDbAsync(db => db.Alerts.AsNoTracking().SingleAsync(a => a.Type == AlertType.NoOneToAsk));
        Assert.Equal("ปาล์มไม่มีคนให้ถามเรื่องคอมพิวเตอร์และอีเมล", alert.Title);
        Assert.Null(alert.PrivateNote);
    }

    [Fact(DisplayName = "กดไม่มีคนให้ถามพร้อมกัน 2 ครั้งได้แถวเดียว")]
    public async Task NoOneToAskConcurrent()
    {
        var (palm, topics) = await PalmTopicsAsync();
        var palm2 = await Factory.LoginAsync(SeedIds.PalmUser);
        var body = new { helpTopicId = TopicId(topics, 2), note = "กดพร้อมกัน" };

        await Task.WhenAll(palm.PostAsJsonAsync("/api/me/no-one-to-ask", body), palm2.PostAsJsonAsync("/api/me/no-one-to-ask", body));

        Assert.Equal(1, await AskRowsAsync());
    }

    [Fact(DisplayName = "ข้อความเกิน 300 ตัวอักษรหลังตัดช่องว่างได้ 400 บอกช่อง note เป็นภาษาไทย")]
    public async Task NoteTooLong()
    {
        var (palm, topics) = await PalmTopicsAsync();

        var ok = await palm.PostAsJsonAsync("/api/me/no-one-to-ask", new { helpTopicId = TopicId(topics, 0), note = $"  {new string('ก', 300)}  " });
        var tooLong = await palm.PostAsJsonAsync("/api/me/no-one-to-ask", new { helpTopicId = TopicId(topics, 1), note = new string('ก', 301) });

        Assert.Equal(HttpStatusCode.NoContent, ok.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
        var body = await tooLong.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("ข้อมูลไม่ถูกต้อง", body.GetProperty("title").GetString());
        Assert.Contains("300", body.GetProperty("errors").GetProperty("note")[0].GetString());
    }

    [Fact(DisplayName = "หัวหน้า ฝ่าย และพนักงานใหม่คนอื่น ไม่รู้ว่าปาล์มกดไม่มีคนให้ถาม")]
    public async Task NoOneToAskPrivate()
    {
        var (palm, topics) = await PalmTopicsAsync();
        await palm.PostAsJsonAsync("/api/me/no-one-to-ask", new { helpTopicId = TopicId(topics, 7), note = SecretNote });
        var palmId = await PalmIdAsync();
        var ake = await Factory.LoginAsync(SeedIds.Ake);
        var kong = await Factory.LoginAsync(SeedIds.Kong);
        var nat = await Factory.LoginAsync(SeedIds.NatUser);

        var bodies = new List<string>();
        foreach (var path in new[] { "/api/new-hires", $"/api/new-hires/{palmId}", $"/api/new-hires/{palmId}/progress", $"/api/new-hires/{palmId}/buddy-candidates" })
            bodies.Add(await ake.GetStringAsync(path));
        bodies.Add(await kong.GetStringAsync("/api/department/tasks"));
        bodies.Add(await nat.GetStringAsync("/api/me/people"));

        Assert.All(bodies, b =>
        {
            Assert.DoesNotContain(SecretNote, b);
            Assert.DoesNotContain("no_one_to_ask", b);
            Assert.DoesNotContain("ไม่มีคนให้ถาม", b);
        });
        Assert.Equal(HttpStatusCode.Forbidden, (await ake.GetAsync("/api/me/people")).StatusCode);
        var natPeople = JsonDocument.Parse(bodies[^1]).RootElement;
        Assert.All(natPeople.GetProperty("topics").EnumerateArray(), t => Assert.Equal(JsonValueKind.Null, t.GetProperty("pending").ValueKind));
    }

    [Fact(DisplayName = "HR ตอบแล้วส่งเรื่องเดิมใหม่ได้ เห็นทั้งเรื่องที่รอและคำตอบเก่า")]
    public async Task AskAgainAfterAnswer()
    {
        var (palm, topics) = await PalmTopicsAsync();
        var topic = TopicId(topics, 4);
        await palm.PostAsJsonAsync("/api/me/no-one-to-ask", new { helpTopicId = topic, note = "บัตรใช้ไม่ได้" });
        await Factory.WithDbAsync(async db =>
        {
            var a = await db.Alerts.SingleAsync(x => x.Type == AlertType.NoOneToAsk);
            (a.ResolvedOn, a.ResolvedById, a.ResolutionNote) = (new DateOnly(2027, 1, 13), SeedIds.Prae, "ให้นกออกบัตรใหม่แล้ว");
            await db.SaveChangesAsync();
        });

        await palm.PostAsJsonAsync("/api/me/no-one-to-ask", new { helpTopicId = topic, note = "ยังใช้ไม่ได้" });

        Assert.Equal(2, await AskRowsAsync());
        var t = (await palm.GetFromJsonAsync<JsonElement>("/api/me/people")).GetProperty("topics")[4];
        Assert.Equal("ยังใช้ไม่ได้", t.GetProperty("pending").GetProperty("note").GetString());
        Assert.Equal("ให้นกออกบัตรใหม่แล้ว", t.GetProperty("lastAnswered").GetProperty("answer").GetString());
        Assert.Equal("2027-01-13", t.GetProperty("lastAnswered").GetProperty("answeredOn").GetString());
    }

    [Fact(DisplayName = "คนที่รู้จักแล้วมาจากภารกิจ meet_three ยังไม่ทำได้รายการว่าง")]
    public async Task KnownPeople()
    {
        var palm = await Factory.LoginAsync(SeedIds.PalmUser);
        var palmId = await PalmIdAsync();
        Assert.Empty((await palm.GetFromJsonAsync<JsonElement>("/api/me/people")).GetProperty("knownPeople").EnumerateArray());

        await Factory.WithDbAsync(async db =>
        {
            db.MissionSubmissions.Add(new MissionSubmission
            {
                Id = Guid.CreateVersion7(), NewHireId = palmId, MissionCode = "meet_three", SubmittedOn = new DateOnly(2027, 1, 21),
                Payload = """{"people":[{"name":"มิ้นท์","topic":"เรื่องหน้าเว็บ"},{"name":"บอส","topic":"การทดสอบ"},{"name":"จูน","topic":"ข้อมูลลูกค้า"}]}""",
            });
            await db.SaveChangesAsync();
        });

        var known = (await palm.GetFromJsonAsync<JsonElement>("/api/me/people")).GetProperty("knownPeople").EnumerateArray().ToList();
        Assert.Equal(["มิ้นท์", "บอส", "จูน"], known.Select(k => k.GetProperty("name").GetString()));
    }
}
