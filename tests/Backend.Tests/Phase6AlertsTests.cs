using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Backend.Data.Seed;
using Backend.Models;
using Backend.Services.Alerts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Backend.Tests;

// SPEC ข้อ 14.2 Phase 6: แจ้งเตือน รวมเรื่องที่ตกลงใน docs/decisions.md (Phase 6)
// ฐานข้อมูลเทสต์ตั้งต้นด้วย DemoSeeder ที่ไม่คิดแจ้งเตือน ทุกเทสต์จึงกด "เริ่มเดโมใหม่" ก่อน เหมือนผู้ใช้จริง
public class Phase6AlertsTests(ApiFactory factory) : ApiTestBase(factory)
{
    private const string SecretNote = "ข้อความลับถึง HR ของปาล์ม 98765";

    private async Task<HttpClient> StartAsync()
    {
        var hr = await Factory.LoginAsync(SeedIds.Prae);
        Assert.Equal(HttpStatusCode.NoContent, (await hr.PostAsync("/api/demo/reset", null)).StatusCode);
        return hr;
    }

    private static async Task<List<JsonElement>> AlertsAsync(HttpClient client)
    {
        var response = await client.GetAsync("/api/alerts");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray().ToList();
    }

    private static List<string> Titles(List<JsonElement> alerts) => alerts.Select(a => a.GetProperty("title").GetString()!).ToList();

    private static async Task AdvanceAsync(HttpClient client, string date) =>
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync("/api/demo/advance", new { date })).StatusCode);

    private Task<int> RowsAsync() => Factory.WithDbAsync(db => db.Alerts.CountAsync());

    /// <summary>เรียกตัวคิดแจ้งเตือนตรงๆ แต่ละครั้งใช้ scope ใหม่ เหมือนคนละ request</summary>
    private async Task EvaluateAsync(Guid newHireId)
    {
        using var scope = Factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<IAlertEvaluator>().EvaluateAsync(newHireId);
    }

    private Task<int> OpenAlertsOfAsync(string externalId, AlertType? type = null) => Factory.WithDbAsync(db => db.Alerts.CountAsync(a =>
        a.ResolvedOn == null && (type == null || a.Type == type)
        && db.NewHires.Any(n => n.Id == a.NewHireId && n.ManpowerExternalId == externalId)));

    private async Task<string> PeriodIdAsync(HttpClient client, string externalId, int no)
    {
        var id = (await Factory.NewHireAsync(externalId)).Id;
        var p = await client.GetFromJsonAsync<JsonElement>($"/api/new-hires/{id}/progress");
        return p.GetProperty("periods").EnumerateArray().Single(x => x.GetProperty("no").GetInt32() == no).GetProperty("id").GetString()!;
    }

    private async Task<(HttpClient Palm, Guid TopicId)> PalmAsksAsync(int topicIndex = 7, string? note = SecretNote)
    {
        var palm = await Factory.LoginAsync(SeedIds.PalmUser);
        var people = await palm.GetFromJsonAsync<JsonElement>("/api/me/people");
        var topicId = people.GetProperty("topics")[topicIndex].GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.NoContent, (await palm.PostAsJsonAsync("/api/me/no-one-to-ask", new { helpTopicId = topicId, note })).StatusCode);
        return (palm, topicId);
    }

    [Fact(DisplayName = "13 ม.ค. แพรเห็นปาล์มยังไม่มี Buddy เอกเห็นนัทรอบ 25 ธ.ค.–7 ม.ค. พร้อมเรื่องที่ติด")]
    public async Task Jan13()
    {
        var hr = await StartAsync();
        var ake = await Factory.LoginAsync(SeedIds.Ake);

        var prae = await AlertsAsync(hr);
        var mine = await AlertsAsync(ake);

        Assert.Equal(["ปาล์มยังไม่มี Buddy เหลือ 3 วันทำการก่อนเริ่มงาน"], Titles(prae));
        Assert.Equal("no_buddy", prae[0].GetProperty("type").GetString());
        Assert.Equal(["นัทยังไม่ได้รับฟีดแบ็กของรอบ 25 ธ.ค.–7 ม.ค."], Titles(mine));
        Assert.Equal("feedback_overdue", mine[0].GetProperty("type").GetString());
        Assert.Equal("นัดคุยสั้นๆ 10 นาที นัทเขียนไว้ว่าติดเรื่อง \"ไม่แน่ใจว่าต้องเขียนละเอียดแค่ไหน\"",
            mine[0].GetProperty("suggestion").GetString());
        Assert.Empty(await AlertsAsync(await Factory.LoginAsync(SeedIds.Pui)));
    }

    [Fact(DisplayName = "เรื่องที่ติดของรอบที่หัวหน้าตอบไปแล้วไม่นับ ไม่มีเรื่องติดให้ชวนถาม")]
    public async Task StuckOnlyFromOpenPeriods()
    {
        var hr = await StartAsync();
        var natId = (await Factory.NewHireAsync("NH-0987")).Id;
        await Factory.WithDbAsync(async db =>
        {
            var updates = await db.ProgressUpdates.Where(u => db.CheckInPeriods.Any(p => p.Id == u.PeriodId && p.NewHireId == natId)).ToListAsync();
            var periodNo = await db.CheckInPeriods.Where(p => p.NewHireId == natId).ToDictionaryAsync(p => p.Id, p => p.No);
            foreach (var u in updates)
                u.StuckWith = periodNo[u.PeriodId] == 8 ? "   " : "เรื่องเก่าที่คุยกันไปแล้ว";
            await db.SaveChangesAsync();
        });

        await EvaluateAsync(natId);

        var alert = (await AlertsAsync(await Factory.LoginAsync(SeedIds.Ake))).Single();
        Assert.Equal("นัดคุยสั้นๆ 10 นาที เริ่มจากถามว่ารอบนี้ติดเรื่องอะไรบ้าง", alert.GetProperty("suggestion").GetString());
    }

    [Fact(DisplayName = "25 ม.ค. เอกเห็น 2 อัน ให้ฟีดแบ็กปาล์มแล้วเหลือ 1 อัน")]
    public async Task Jan25()
    {
        var hr = await StartAsync();
        var ake = await Factory.LoginAsync(SeedIds.Ake);
        await AdvanceAsync(hr, "2027-01-25");

        var before = await AlertsAsync(ake);
        var period1 = await PeriodIdAsync(ake, "NH-1001", 1);
        var feedback = await ake.PutAsJsonAsync($"/api/periods/{period1}/feedback",
            new { verdict = "on_track", message = "สัปดาห์แรกทำได้ดีมาก", nextStep = (string?)null });
        var after = await AlertsAsync(ake);

        Assert.Equal(["ปาล์มยังไม่ได้รับฟีดแบ็กของรอบ 18–22 ม.ค.", "นัทยังไม่ได้รับฟีดแบ็กของรอบ 8–21 ม.ค."], Titles(before).Order().Reverse());
        Assert.Equal("นัดคุยสั้นๆ 10 นาที เริ่มจากถามว่ารอบนี้ติดเรื่องอะไรบ้าง",
            before.Single(a => a.GetProperty("title").GetString()!.StartsWith("ปาล์ม")).GetProperty("suggestion").GetString());
        Assert.Equal(HttpStatusCode.NoContent, feedback.StatusCode);
        Assert.Equal(["นัทยังไม่ได้รับฟีดแบ็กของรอบ 8–21 ม.ค."], Titles(after));
        // รอบใหม่ของนัทเลยกำหนด แก้อันเดิม ไม่สร้างเพิ่ม และปาล์มเริ่มงานแล้วแต่ยังไม่มี Buddy
        var natId = (await Factory.NewHireAsync("NH-0987")).Id;
        Assert.Equal(1, await Factory.WithDbAsync(db => db.Alerts.CountAsync(a => a.Type == AlertType.FeedbackOverdue && a.NewHireId == natId)));
        Assert.Equal(["ปาล์มเริ่มงานแล้วแต่ยังไม่มี Buddy"], Titles(await AlertsAsync(hr)));
    }

    [Fact(DisplayName = "เรียก EvaluateAsync 3 ครั้ง และพร้อมกัน 5 ครั้ง แจ้งเตือนไม่เพิ่ม")]
    public async Task Idempotent()
    {
        await StartAsync();
        var palmId = (await Factory.NewHireAsync("NH-1001")).Id;
        var natId = (await Factory.NewHireAsync("NH-0987")).Id;
        var rows = await RowsAsync();

        for (var i = 0; i < 3; i++) await EvaluateAsync(palmId);
        await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => EvaluateAsync(natId)));
        await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => EvaluateAsync(palmId)));

        Assert.Equal(2, rows);
        Assert.Equal(rows, await RowsAsync());
    }

    [Fact(DisplayName = "เลือก Buddy แล้ว no_buddy หายเอง แถวยังอยู่เป็นประวัติ")]
    public async Task NoBuddyResolvesItself()
    {
        var hr = await StartAsync();
        var palmId = (await Factory.NewHireAsync("NH-1001")).Id;

        await hr.PutAsJsonAsync($"/api/new-hires/{palmId}/buddy", new { userId = SeedIds.Mint });

        Assert.Empty(await AlertsAsync(hr));
        var row = await Factory.WithDbAsync(db => db.Alerts.AsNoTracking().SingleAsync(a => a.Type == AlertType.NoBuddy));
        Assert.Equal(new DateOnly(2027, 1, 13), row.ResolvedOn);
        Assert.Null(row.ResolvedById);
    }

    [Theory(DisplayName = "เมษาเริ่ม 1 ก.พ. ไม่มี Buddy: 26 ม.ค. ยังไม่แจ้ง 27 ม.ค. แจ้ง")]
    [InlineData("2027-01-26", false)]
    [InlineData("2027-01-27", true)]
    public async Task MesaNoBuddy(string date, bool alerted)
    {
        var hr = await StartAsync();
        var accept = await hr.PostAsync($"/api/hr/inbox/{await Factory.MesaInboxIdAsync()}/accept", null);
        Assert.Equal(HttpStatusCode.Created, accept.StatusCode);

        await AdvanceAsync(hr, date);

        Assert.Equal(alerted, Titles(await AlertsAsync(hr)).Any(t => t.StartsWith("เมษายังไม่มี Buddy")));
    }

    [Fact(DisplayName = "หลังวันที่ 119 ไม่แจ้งและปิดอันที่ค้าง")]
    public async Task AfterProbation()
    {
        var hr = await StartAsync();

        await AdvanceAsync(hr, "2027-02-13"); // นัทวันที่ 121

        var ake = await AlertsAsync(await Factory.LoginAsync(SeedIds.Ake));
        Assert.DoesNotContain(ake, a => a.GetProperty("newHireName").GetString() == "นัท");
        Assert.Equal(0, await OpenAlertsOfAsync("NH-0987"));
    }

    [Fact(DisplayName = "ปาล์มกดไม่มีคนให้ถาม แพรเห็นพร้อมข้อความ เอกไม่รู้เลย แพรตอบแล้วปาล์มเห็นคำตอบ")]
    public async Task NoOneToAskFlow()
    {
        var hr = await StartAsync();
        var ake = await Factory.LoginAsync(SeedIds.Ake);
        var akeBefore = await ake.GetStringAsync("/api/alerts");
        var (palm, _) = await PalmAsksAsync();

        var prae = await AlertsAsync(hr);
        var akeAfter = await ake.GetStringAsync("/api/alerts");

        var ask = prae.Single(a => a.GetProperty("type").GetString() == "no_one_to_ask");
        Assert.Equal("ปาล์มไม่มีคนให้ถามเรื่องที่ไม่สบายใจจะคุยกับหัวหน้า", ask.GetProperty("title").GetString());
        Assert.Equal(SecretNote, ask.GetProperty("privateNote").GetString());
        Assert.Equal("เรื่องที่ไม่สบายใจจะคุยกับหัวหน้า", ask.GetProperty("helpTopicTitle").GetString());
        // หัวหน้า: รายการ จำนวน และคำตอบเหมือนเดิมทุกตัวอักษร ไม่มีชนิด ข้อความ หรือช่อง privateNote
        Assert.Equal(akeBefore, akeAfter);
        Assert.DoesNotContain("no_one_to_ask", akeAfter);
        Assert.DoesNotContain("privateNote", akeAfter);
        Assert.DoesNotContain("ไม่มีคนให้ถาม", akeAfter);
        Assert.DoesNotContain(SecretNote, akeAfter);

        var resolve = await hr.PostAsJsonAsync($"/api/alerts/{ask.GetProperty("id").GetGuid()}/resolve", new { note = "  คุยกับแพรได้เลย โทรหาได้ทุกวัน  " });

        Assert.Equal(HttpStatusCode.NoContent, resolve.StatusCode);
        Assert.DoesNotContain(Titles(await AlertsAsync(hr)), t => t.Contains("ไม่มีคนให้ถาม"));
        var topic = (await palm.GetFromJsonAsync<JsonElement>("/api/me/people")).GetProperty("topics")[7];
        Assert.Equal("คุยกับแพรได้เลย โทรหาได้ทุกวัน", topic.GetProperty("lastAnswered").GetProperty("answer").GetString());
        Assert.Equal(JsonValueKind.Null, topic.GetProperty("pending").ValueKind);
    }

    [Fact(DisplayName = "ปิดแจ้งเตือนโดยไม่กรอกหรือกรอกไม่ถึง 5 ตัวอักษรหลังตัดช่องว่างได้ 400")]
    public async Task ResolveNeedsNote()
    {
        var hr = await StartAsync();
        await PalmAsksAsync();
        var id = (await AlertsAsync(hr)).Single(a => a.GetProperty("type").GetString() == "no_one_to_ask").GetProperty("id").GetGuid();

        foreach (var note in new string?[] { null, "", "  ก ข  ", new string('ก', 301) })
        {
            var response = await hr.PostAsJsonAsync($"/api/alerts/{id}/resolve", new { note });
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("ข้อมูลไม่ถูกต้อง", body.GetProperty("title").GetString());
            Assert.True(body.GetProperty("errors").TryGetProperty("note", out _));
        }
    }

    [Fact(DisplayName = "ปิดซ้ำได้ 409 ALERT_RESOLVED ปิดชนิดที่หายเองได้ 409 ALERT_AUTO หัวหน้าปิดได้ 403")]
    public async Task ResolveRules()
    {
        var hr = await StartAsync();
        await PalmAsksAsync();
        var alerts = await AlertsAsync(hr);
        var ask = alerts.Single(a => a.GetProperty("type").GetString() == "no_one_to_ask").GetProperty("id").GetGuid();
        var noBuddy = alerts.Single(a => a.GetProperty("type").GetString() == "no_buddy").GetProperty("id").GetGuid();
        var body = new { note = "ส่งเรื่องให้หัวหน้าทีมแล้ว" };

        var results = await Task.WhenAll(hr.PostAsJsonAsync($"/api/alerts/{ask}/resolve", body), hr.PostAsJsonAsync($"/api/alerts/{ask}/resolve", body));
        var auto = await hr.PostAsJsonAsync($"/api/alerts/{noBuddy}/resolve", body);
        var missing = await hr.PostAsJsonAsync($"/api/alerts/{Guid.NewGuid()}/resolve", body);
        var ake = await Factory.LoginAsync(SeedIds.Ake);

        Assert.Equal([HttpStatusCode.NoContent, HttpStatusCode.Conflict], results.Select(r => r.StatusCode).Order());
        Assert.Equal("ALERT_RESOLVED", await results.Single(r => r.StatusCode == HttpStatusCode.Conflict).CodeAsync());
        Assert.Equal(HttpStatusCode.Conflict, auto.StatusCode);
        Assert.Equal("ALERT_AUTO", await auto.CodeAsync());
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await ake.PostAsJsonAsync($"/api/alerts/{ask}/resolve", body)).StatusCode);
    }

    [Fact(DisplayName = "ฝ่ายและพนักงานใหม่เรียก /alerts ได้ 403")]
    public async Task Forbidden()
    {
        await StartAsync();
        foreach (var user in new[] { SeedIds.Kong, SeedIds.PalmUser })
        {
            var client = await Factory.LoginAsync(user);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/alerts")).StatusCode);
        }
    }
}
