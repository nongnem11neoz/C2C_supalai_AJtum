using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Backend.Data.Seed;
using Microsoft.EntityFrameworkCore;

namespace Backend.Tests;

// SPEC ข้อ 14.2 Phase 3: ซ้อมวันแรก ตัวเลขยึดตารางในข้อ 8.3 และตัวอย่างในข้อ 9.2
public class Phase3DayOneTests(ApiFactory factory) : ApiTestBase(factory)
{
    private async Task<(HttpClient Hr, Guid PalmId)> HrAndPalmAsync() =>
        (await Factory.LoginAsync(SeedIds.Prae), (await Factory.NewHireAsync("NH-1001")).Id);

    private static async Task<JsonElement> DayOneAsync(HttpClient hr, Guid id, string? startDate = null)
    {
        var response = await hr.GetAsync($"/api/new-hires/{id}/day-one" + (startDate is null ? "" : $"?startDate={startDate}"));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static (int, int, int) Counts(JsonElement d) =>
        (d.GetProperty("blockedSlots").GetInt32(), d.GetProperty("atRiskSlots").GetInt32(), d.GetProperty("waitingMinutes").GetInt32());

    [Fact(DisplayName = "ผลของปาล์มตรงกับตัวอย่างในข้อ 9.2")]
    public async Task PalmMatchesSpec()
    {
        var (hr, palmId) = await HrAndPalmAsync();

        var d = await DayOneAsync(hr, palmId);

        Assert.Equal("2027-01-13", d.GetProperty("today").GetString());
        Assert.Equal("2027-01-18", d.GetProperty("startDate").GetString());
        Assert.Equal(3, d.GetProperty("workdaysLeft").GetInt32());
        Assert.Equal((4, 2, 240), Counts(d));
        Assert.Equal(4, d.GetProperty("pendingThings").GetInt32());
        Assert.Equal(3, d.GetProperty("pendingPeople").GetInt32());
        Assert.Equal("2027-01-22", d.GetProperty("earliestClearDate").GetString());

        var slots = d.GetProperty("slots").EnumerateArray().ToList();
        Assert.Equal(7, slots.Count);
        Assert.Equal(["08:30:00", "10:30:00", "11:00:00", "15:00:00"],
            slots.Where(s => s.GetProperty("state").GetString() == "blocked").Select(s => s.GetProperty("startTime").GetString()));
        var first = slots[0];
        Assert.Equal("รายงานตัว รับบัตรพนักงาน", first.GetProperty("title").GetString());
        Assert.Equal("ล็อบบี้ ชั้น 1", first.GetProperty("place").GetString());
        Assert.Equal(["ทำบัตรพนักงาน"], first.GetProperty("pending").EnumerateArray().Select(x => x.GetString()));
        Assert.Equal(["card:photo"], first.GetProperty("causeIds").EnumerateArray().Select(x => x.GetString()));

        var causes = d.GetProperty("causes").EnumerateArray().ToList();
        Assert.Equal(["notebook", "card:photo"], causes.Select(c => c.GetProperty("id").GetString()));
        Assert.Equal([3, 1], causes.Select(c => c.GetProperty("affectedSlots").GetInt32()));
        Assert.Equal("IT เตรียมโน้ตบุ๊กปกติใช้ 6 วันทำการ แต่เหลือ 3 วันทำการก่อนเริ่มงาน", causes[0].GetProperty("text").GetString());
        Assert.Equal("ใช้เครื่องสำรองไปก่อน", causes[0].GetProperty("workaroundName").GetString());
        Assert.Equal("ธุรการยังทำบัตรพนักงานไม่ได้ เพราะปาล์มยังไม่ได้ส่งรูปถ่าย", causes[1].GetProperty("text").GetString());
        Assert.Equal("photo", causes[1].GetProperty("documentCode").GetString());
        Assert.Equal("ออกบัตรชั่วคราว", causes[1].GetProperty("workaroundName").GetString());

        Assert.Empty(d.GetProperty("activeWorkarounds").EnumerateArray());
        Assert.All(d.GetProperty("people").EnumerateArray(), p => Assert.False(p.GetProperty("ready").GetBoolean()));
    }

    [Fact(DisplayName = "ขอทางแก้โน้ตบุ๊กแล้วได้ 1/5/30 ยกเลิกแล้วกลับเป็น 4/2/240")]
    public async Task WorkaroundThenCancel()
    {
        var (hr, palmId) = await HrAndPalmAsync();
        var notebook = await Factory.TaskIdAsync("NH-1001", "notebook");

        var request = await hr.PutAsJsonAsync($"/api/tasks/{notebook}/workaround", new { requested = true });
        var during = await DayOneAsync(hr, palmId);
        var cancel = await hr.PutAsJsonAsync($"/api/tasks/{notebook}/workaround", new { requested = false });
        var after = await DayOneAsync(hr, palmId);

        Assert.Equal(HttpStatusCode.NoContent, request.StatusCode);
        Assert.Equal((1, 5, 30), Counts(during));
        var active = Assert.Single(during.GetProperty("activeWorkarounds").EnumerateArray());
        Assert.Equal("IT", active.GetProperty("departmentName").GetString());
        Assert.Equal(HttpStatusCode.NoContent, cancel.StatusCode);
        Assert.Equal((4, 2, 240), Counts(after));
    }

    [Fact(DisplayName = "ลอง startDate=2027-01-22 ได้ 0 ช่วง และวันเริ่มงานไม่เปลี่ยน")]
    public async Task TrialDateDoesNotSave()
    {
        var (hr, palmId) = await HrAndPalmAsync();

        var d = await DayOneAsync(hr, palmId, "2027-01-22");

        Assert.Equal((0, 6, 0), Counts(d));
        Assert.True(d.GetProperty("isTrial").GetBoolean());
        Assert.Equal("2027-01-18", d.GetProperty("currentStartDate").GetString());
        Assert.Equal(new DateOnly(2027, 1, 18), (await Factory.NewHireAsync("NH-1001")).StartDate);
    }

    [Theory(DisplayName = "ลองเลื่อนวันตามตารางข้อ 8.3")]
    [InlineData("2027-01-20", 3, 3, 210)]
    [InlineData("2027-01-21", 2, 4, 180)]
    public async Task TrialDates(string date, int blocked, int atRisk, int minutes)
    {
        var (hr, palmId) = await HrAndPalmAsync();
        Assert.Equal((blocked, atRisk, minutes), Counts(await DayOneAsync(hr, palmId, date)));
    }

    [Theory(DisplayName = "ลองวันที่ไม่ถูกต้องได้ 400 START_DATE_INVALID")]
    [InlineData("2027-01-16")] // วันเสาร์
    [InlineData("2027-01-13")] // วันนี้
    public async Task TrialDateInvalid(string date)
    {
        var (hr, palmId) = await HrAndPalmAsync();
        var response = await hr.GetAsync($"/api/new-hires/{palmId}/day-one?startDate={date}");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("START_DATE_INVALID", await response.CodeAsync());
    }

    [Theory(DisplayName = "หัวหน้าและฝ่ายเรียกซ้อมวันแรกได้ 403")]
    [InlineData("00000000-0000-0000-0000-000000000002")] // เอก หัวหน้าของปาล์ม
    [InlineData("00000000-0000-0000-0000-000000000004")] // ก้อง IT
    public async Task OnlyHr(string userId)
    {
        var palmId = (await Factory.NewHireAsync("NH-1001")).Id;
        var client = await Factory.LoginAsync(Guid.Parse(userId));

        var response = await client.GetAsync($"/api/new-hires/{palmId}/day-one");
        var workaround = await client.PutAsJsonAsync($"/api/tasks/{await Factory.TaskIdAsync("NH-1001", "notebook")}/workaround", new { requested = true });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, workaround.StatusCode);
    }

    [Fact(DisplayName = "คนที่เริ่มงานแล้วไม่จำลอง ตอบ started เป็น true")]
    public async Task StartedNotSimulated()
    {
        var hr = await Factory.LoginAsync(SeedIds.Prae);
        var d = await DayOneAsync(hr, (await Factory.NewHireAsync("NH-0987")).Id);

        Assert.True(d.GetProperty("started").GetBoolean());
        Assert.Empty(d.GetProperty("slots").EnumerateArray());
    }

    [Fact(DisplayName = "ขอทางแก้กับงานที่ไม่มีทางแก้ได้ 409 NO_WORKAROUND")]
    public async Task NoWorkaround()
    {
        var (hr, _) = await HrAndPalmAsync();
        var response = await hr.PutAsJsonAsync($"/api/tasks/{await Factory.TaskIdAsync("NH-1001", "email")}/workaround", new { requested = true });
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("NO_WORKAROUND", await response.CodeAsync());
    }

    [Fact(DisplayName = "ยกเลิกทางแก้ที่ฝ่ายจัดให้แล้วได้ 409 WORKAROUND_LOCKED")]
    public async Task WorkaroundLocked()
    {
        var (hr, _) = await HrAndPalmAsync();
        var notebook = await Factory.TaskIdAsync("NH-1001", "notebook");
        await hr.PutAsJsonAsync($"/api/tasks/{notebook}/workaround", new { requested = true });
        await (await Factory.LoginAsync(SeedIds.Kong)).PostAsync($"/api/tasks/{notebook}/workaround-done", null);

        var response = await hr.PutAsJsonAsync($"/api/tasks/{notebook}/workaround", new { requested = false });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("WORKAROUND_LOCKED", await response.CodeAsync());
    }

    [Fact(DisplayName = "ทางแก้ของงานที่เสร็จแล้วไม่อยู่ในทางแก้ที่ขอไว้แล้ว")]
    public async Task DoneTaskHidesWorkaround()
    {
        var (hr, palmId) = await HrAndPalmAsync();
        var notebook = await Factory.TaskIdAsync("NH-1001", "notebook");
        await hr.PutAsJsonAsync($"/api/tasks/{notebook}/workaround", new { requested = true });

        var done = await (await Factory.LoginAsync(SeedIds.Kong)).PostAsJsonAsync($"/api/tasks/{notebook}/status", new { status = "done" });
        var d = await DayOneAsync(hr, palmId);

        Assert.Equal(HttpStatusCode.NoContent, done.StatusCode);
        Assert.Empty(d.GetProperty("activeWorkarounds").EnumerateArray());
    }

    [Fact(DisplayName = "เตือนเอกสาร: เตือนซ้ำไม่ error และไม่เปลี่ยนวันที่ เอกสารที่ส่งแล้วได้ 409 DOCUMENT_SUBMITTED")]
    public async Task DocumentReminder()
    {
        var (hr, palmId) = await HrAndPalmAsync();

        var first = await hr.PostAsJsonAsync($"/api/new-hires/{palmId}/document-reminder", new { code = "photo" });
        await (await Factory.LoginAsync(SeedIds.Prae)).PostAsJsonAsync("/api/demo/advance", new { date = "2027-01-14" });
        var again = await hr.PostAsJsonAsync($"/api/new-hires/{palmId}/document-reminder", new { code = "photo" });
        var submitted = await hr.PostAsJsonAsync($"/api/new-hires/{palmId}/document-reminder", new { code = "contract" });

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, again.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, submitted.StatusCode);
        Assert.Equal("DOCUMENT_SUBMITTED", await submitted.CodeAsync());
        var remindedOn = await Factory.WithDbAsync(db => db.NewHireDocuments.Where(d => d.NewHireId == palmId && d.Code == "photo").Select(d => d.RemindedOn).SingleAsync());
        Assert.Equal(new DateOnly(2027, 1, 13), remindedOn);
    }

    [Fact(DisplayName = "ตารางหน้า HR ได้ผลแบบย่อของปาล์ม ติด 4 ช่วง")]
    public async Task HrTableBrief()
    {
        var hr = await Factory.LoginAsync(SeedIds.Prae);
        var rows = await hr.GetFromJsonAsync<JsonElement>("/api/new-hires");

        var palm = rows.EnumerateArray().Single(r => r.GetProperty("name").GetString() == "ปาล์ม").GetProperty("dayOne");
        var nat = rows.EnumerateArray().Single(r => r.GetProperty("name").GetString() == "นัท").GetProperty("dayOne");
        Assert.Equal((4, 2, false), (palm.GetProperty("blockedSlots").GetInt32(), palm.GetProperty("atRiskSlots").GetInt32(), palm.GetProperty("started").GetBoolean()));
        Assert.True(nat.GetProperty("started").GetBoolean());
    }
}
