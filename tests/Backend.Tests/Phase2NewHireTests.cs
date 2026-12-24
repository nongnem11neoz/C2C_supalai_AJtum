using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Backend.Data.Seed;
using Backend.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend.Tests;

// SPEC ข้อ 14.2 Phase 2: รับพนักงานใหม่, จุดรับข้อมูลจาก Manpower, ใครเห็นใคร, เลื่อนวันเริ่มงาน
public class Phase2NewHireTests(ApiFactory factory) : ApiTestBase(factory)
{
    private const string ApiKey = "dev-only-key";

    [Fact(DisplayName = "รับเมษาแล้วได้ 10 งาน 8 เอกสาร 21 ตาราง 11 รอบ 3 นัด")]
    public async Task AcceptMesa()
    {
        var hr = await Factory.LoginAsync(SeedIds.Prae);
        var response = await hr.PostAsync($"/api/hr/inbox/{await Factory.MesaInboxIdAsync()}/accept", null);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var counts = await Factory.WithDbAsync(async db =>
        {
            var n = await db.NewHires.Include(x => x.ChecklistItems).Include(x => x.Documents).Include(x => x.ScheduleItems)
                .Include(x => x.Periods).Include(x => x.Milestones).SingleAsync(x => x.ManpowerExternalId == "NH-1002");
            return (n.ChecklistItems.Count, n.Documents.Count, n.ScheduleItems.Count, n.Periods.Count, n.Milestones.Count);
        });
        Assert.Equal((10, 8, 21, 11, 3), counts);
    }

    [Fact(DisplayName = "กดรับพร้อมกัน 2 ครั้งได้พนักงานคนเดียว อีกครั้ง 409 ALREADY_ACCEPTED")]
    public async Task AcceptTwiceAtOnce()
    {
        var id = await Factory.MesaInboxIdAsync();
        var (a, b) = (await Factory.LoginAsync(SeedIds.Prae), await Factory.LoginAsync(SeedIds.Prae));

        var responses = await Task.WhenAll(a.PostAsync($"/api/hr/inbox/{id}/accept", null), b.PostAsync($"/api/hr/inbox/{id}/accept", null));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Created);
        var conflict = Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Conflict);
        Assert.Equal("ALREADY_ACCEPTED", await conflict.CodeAsync());
        Assert.Equal(1, await Factory.WithDbAsync(db => db.NewHires.CountAsync(n => n.ManpowerExternalId == "NH-1002")));
    }

    [Fact(DisplayName = "ปุ้ยขอดูปาล์มได้ 404 และเห็นเมษาหลังรับแล้วคนเดียว")]
    public async Task ManagerSeesOwnTeamOnly()
    {
        var hr = await Factory.LoginAsync(SeedIds.Prae);
        await hr.PostAsync($"/api/hr/inbox/{await Factory.MesaInboxIdAsync()}/accept", null);
        var palm = await Factory.NewHireAsync("NH-1001");
        var pui = await Factory.LoginAsync(SeedIds.Pui);

        var detail = await pui.GetAsync($"/api/new-hires/{palm.Id}");
        var list = await pui.GetFromJsonAsync<JsonElement>("/api/new-hires");

        Assert.Equal(HttpStatusCode.NotFound, detail.StatusCode);
        Assert.Equal(["เมษา"], list.EnumerateArray().Select(r => r.GetProperty("name").GetString()));
    }

    [Fact(DisplayName = "หัวหน้าไม่เห็นผลซ้อมวันแรก และ HR เห็นทุกคน")]
    public async Task ListByRole()
    {
        var hrList = await (await Factory.LoginAsync(SeedIds.Prae)).GetFromJsonAsync<JsonElement>("/api/new-hires");
        var akeList = await (await Factory.LoginAsync(SeedIds.Ake)).GetFromJsonAsync<JsonElement>("/api/new-hires");

        Assert.Equal(2, hrList.GetArrayLength());
        Assert.All(akeList.EnumerateArray(), r => Assert.Equal(JsonValueKind.Null, r.GetProperty("dayOne").ValueKind));
        var nat = akeList.EnumerateArray().Single(r => r.GetProperty("name").GetString() == "นัท");
        Assert.Equal(90, nat.GetProperty("dayNo").GetInt32());
        Assert.Equal(3, nat.GetProperty("preparedCount").GetInt32());
    }

    [Fact(DisplayName = "ส่งข้อมูลจาก Manpower ไม่มี key ได้ 401")]
    public async Task ManpowerWithoutKey()
    {
        var response = await Factory.CreateClient().PostAsJsonAsync("/api/integrations/manpower/new-hires", ManpowerBody("NH-2001"));
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact(DisplayName = "ส่งข้อมูลจาก Manpower ซ้ำได้ 200 ไม่เพิ่มแถว")]
    public async Task ManpowerDuplicate()
    {
        var client = ManpowerClient();
        var first = await client.PostAsJsonAsync("/api/integrations/manpower/new-hires", ManpowerBody("NH-2001"));
        var second = await client.PostAsJsonAsync("/api/integrations/manpower/new-hires", ManpowerBody("NH-2001"));

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Equal(1, await Factory.WithDbAsync(db => db.ManpowerInboxItems.CountAsync(i => i.ExternalId == "NH-2001")));
    }

    [Fact(DisplayName = "ส่ง ExternalId ซ้ำแบบมีช่องว่างได้ 200 รหัสเดิม และไม่เพิ่มแถว")]
    public async Task ManpowerDuplicateWithSpaces()
    {
        var mesaId = await Factory.MesaInboxIdAsync();
        var before = await Factory.WithDbAsync(db => db.ManpowerInboxItems.CountAsync());

        var response = await ManpowerClient().PostAsJsonAsync("/api/integrations/manpower/new-hires", ManpowerBody(" NH-1002 "));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(mesaId, body.GetProperty("id").GetGuid());
        Assert.Equal(before, await Factory.WithDbAsync(db => db.ManpowerInboxItems.CountAsync()));
    }

    [Fact(DisplayName = "ส่งเลขบัตรประชาชนมาด้วยแล้วไม่มีค่านั้นในฐานข้อมูล")]
    public async Task ManpowerDropsNationalId()
    {
        const string nationalId = "1103700012345";
        var body = ManpowerBody("NH-2002");
        body["nationalId"] = nationalId;
        body["birthDate"] = "1999-05-01";

        var response = await ManpowerClient().PostAsJsonAsync("/api/integrations/manpower/new-hires", body);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        // ค้นทุกช่องของทุกแถวในตารางที่เกี่ยวกับคน
        var found = await Factory.WithDbAsync(db => db.Database.SqlQueryRaw<int>(
            """
            SELECT COUNT(*)::int AS "Value" FROM (
              SELECT row_to_json(i)::text AS t FROM "ManpowerInboxItems" i
              UNION ALL SELECT row_to_json(n)::text FROM "NewHires" n
              UNION ALL SELECT row_to_json(u)::text FROM "Users" u) x
            WHERE t LIKE '%' || {0} || '%' OR t LIKE '%1999-05-01%'
            """, nationalId).SingleAsync());
        Assert.Equal(0, found);
    }

    [Fact(DisplayName = "ส่งหัวหน้าที่ไม่มีในระบบได้ 400 และบอกว่าช่อง managerId ผิด")]
    public async Task ManpowerUnknownManager()
    {
        var body = ManpowerBody("NH-2003");
        body["managerId"] = SeedIds.Mint; // มิ้นท์ไม่ใช่หัวหน้า

        var response = await ManpowerClient().PostAsJsonAsync("/api/integrations/manpower/new-hires", body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(problem.GetProperty("errors").TryGetProperty("managerId", out _));
        Assert.Equal(0, await Factory.WithDbAsync(db => db.ManpowerInboxItems.CountAsync(i => i.ExternalId == "NH-2003")));
    }

    [Fact(DisplayName = "เลื่อนวันเริ่มงานแล้วทุกวันที่ย้ายตาม และเป้าหมายรอบ 1 ยังอยู่")]
    public async Task ChangeStartDateKeepsContent()
    {
        var palm = await Factory.NewHireAsync("NH-1001");
        await Factory.WithDbAsync(async db =>
        {
            var period1 = await db.CheckInPeriods.SingleAsync(p => p.NewHireId == palm.Id && p.No == 1);
            db.Goals.Add(new Goal { Id = Guid.CreateVersion7(), PeriodId = period1.Id, Title = "เป้าหมายทดสอบ", DoneWhen = "เสร็จแล้ว", CreatedOn = new(2027, 1, 13) });
            await db.SaveChangesAsync();
        });
        var hr = await Factory.LoginAsync(SeedIds.Prae);

        var response = await hr.PatchAsJsonAsync($"/api/new-hires/{palm.Id}/start-date", new { startDate = "2027-01-20" });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        await Factory.WithDbAsync(async db =>
        {
            var n = await db.NewHires.AsNoTracking().Include(x => x.ChecklistItems).Include(x => x.ScheduleItems)
                .Include(x => x.Milestones).Include(x => x.Periods).ThenInclude(p => p.Goals).SingleAsync(x => x.Id == palm.Id);
            Assert.Equal(new DateOnly(2027, 1, 20), n.StartDate);
            Assert.Equal(new DateOnly(2027, 1, 13), n.ChecklistItems.Single(i => i.TemplateCode == "email").StartBy);
            Assert.Equal(new DateOnly(2027, 1, 20), n.ScheduleItems.First(s => s.WorkdayNo == 1).Date);
            Assert.Equal(new DateOnly(2027, 2, 16), n.ScheduleItems.Single(s => s.WorkdayNo == 20).Date);
            var period1 = n.Periods.Single(p => p.No == 1);
            Assert.Equal((new DateOnly(2027, 1, 20), new DateOnly(2027, 1, 26)), (period1.StartsOn, period1.DueOn));
            Assert.Equal(11, n.Periods.Count);
            Assert.Equal(new DateOnly(2027, 3, 19), n.Milestones.Single(m => m.Kind == MilestoneKind.Day60).DueOn);
            Assert.Equal("เป้าหมายทดสอบ", Assert.Single(period1.Goals).Title);
        });
    }

    [Theory(DisplayName = "เลื่อนวันเริ่มงานไม่ได้ ได้ 400 START_DATE_INVALID")]
    [InlineData("NH-1001", "2027-01-16")] // วันเสาร์
    [InlineData("NH-1001", "2027-01-13")] // วันนี้
    [InlineData("NH-0987", "2027-01-20")] // นัทเริ่มงานไปแล้ว
    public async Task ChangeStartDateInvalid(string externalId, string date)
    {
        var newHire = await Factory.NewHireAsync(externalId);
        var hr = await Factory.LoginAsync(SeedIds.Prae);

        var response = await hr.PatchAsJsonAsync($"/api/new-hires/{newHire.Id}/start-date", new { startDate = date });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("START_DATE_INVALID", await response.CodeAsync());
    }

    private HttpClient ManpowerClient()
    {
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Api-Key", ApiKey);
        return client;
    }

    private static Dictionary<string, object> ManpowerBody(string externalId) => new()
    {
        ["externalId"] = externalId, ["requestNo"] = "MP-2570-099", ["title"] = "นาย",
        ["firstNameTh"] = "ทดสอบ", ["lastNameTh"] = "ระบบดี", ["firstNameEn"] = "Test", ["lastNameEn"] = "Rabobdee",
        ["email"] = "test.r@example.com", ["phone"] = "080-000-2001", ["employmentType"] = "พนักงานประจำ",
        ["hiredOn"] = "2027-01-12", ["position"] = "Data Analyst", ["teamCode"] = "data", ["track"] = "office",
        ["managerId"] = SeedIds.Pui, ["startDate"] = "2027-02-08",
    };
}
