using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Backend.Data.Seed;
using Backend.Models;
using Backend.Rules;
using Microsoft.EntityFrameworkCore;

namespace Backend.Tests;

// SPEC ข้อ 14.2 Phase 4: เป้าหมายและฟีดแบ็ก ตัวเลขยึดตารางในข้อ 8.5 และประวัติของนัทในข้อ 12.7
public class Phase4ProgressTests(ApiFactory factory) : ApiTestBase(factory)
{
    private static readonly object Goal = new { title = "แก้หน้า login ให้ใช้บนมือถือได้", doneWhen = "Buddy ตรวจแล้ว", isFirstTask = false };

    private async Task<JsonElement> ProgressAsync(HttpClient client, string externalId)
    {
        var id = (await Factory.NewHireAsync(externalId)).Id;
        var response = await client.GetAsync($"/api/new-hires/{id}/progress");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static JsonElement Period(JsonElement progress, int no) =>
        progress.GetProperty("periods").EnumerateArray().Single(p => p.GetProperty("no").GetInt32() == no);

    private static string Id(JsonElement e) => e.GetProperty("id").GetString()!;

    private Task<ItemStatus> ManagerItemAsync(string code) => Factory.WithDbAsync(db => db.ChecklistItems.AsNoTracking()
        .Where(i => i.TemplateCode == code && db.NewHires.Any(n => n.Id == i.NewHireId && n.ManpowerExternalId == "NH-1001"))
        .Select(i => i.Status).SingleAsync());

    private static async Task AdvanceAsync(HttpClient client, string date) =>
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync("/api/demo/advance", new { date })).StatusCode);

    [Fact(DisplayName = "เอกเห็นนัทวันที่ 90 มีฟีดแบ็ก 7 รอบ รอบ 8 ยังไม่มี และฟอร์มเปิดที่รอบ 8")]
    public async Task NatHistory()
    {
        var ake = await Factory.LoginAsync(SeedIds.Ake);

        var p = await ProgressAsync(ake, "NH-0987");

        Assert.Equal(90, p.GetProperty("dayNo").GetInt32());
        Assert.Equal(29, p.GetProperty("daysLeft").GetInt32());
        Assert.Equal(9, p.GetProperty("currentPeriodNo").GetInt32());
        Assert.Equal(8, p.GetProperty("feedbackPeriodNo").GetInt32());
        var periods = p.GetProperty("periods").EnumerateArray().ToList();
        Assert.Equal(11, periods.Count);
        Assert.Equal(7, periods.Count(x => x.GetProperty("feedback").ValueKind == JsonValueKind.Object));
        Assert.Equal(JsonValueKind.Null, Period(p, 8).GetProperty("feedback").ValueKind);
        Assert.True(Period(p, 8).GetProperty("isOverdue").GetBoolean());
        Assert.Equal("2026-12-25", Period(p, 8).GetProperty("startsOn").GetString());
        Assert.Equal("2027-01-07", Period(p, 8).GetProperty("dueOn").GetString());
        Assert.Equal(7, p.GetProperty("latestFeedback").GetProperty("periodNo").GetInt32());
        Assert.Equal("day_90", p.GetProperty("nextTalk").GetProperty("kind").GetString());
        Assert.Equal("2027-01-13", p.GetProperty("nextTalk").GetProperty("on").GetString());
    }

    [Fact(DisplayName = "เป้าหมายข้อที่ 4 ได้ 409 GOAL_LIMIT")]
    public async Task GoalLimit()
    {
        var ake = await Factory.LoginAsync(SeedIds.Ake);
        var period1 = Id(Period(await ProgressAsync(ake, "NH-1001"), 1));

        for (var i = 0; i < 3; i++)
            Assert.Equal(HttpStatusCode.Created, (await ake.PostAsJsonAsync($"/api/periods/{period1}/goals", Goal)).StatusCode);
        var fourth = await ake.PostAsJsonAsync($"/api/periods/{period1}/goals", Goal);

        Assert.Equal(HttpStatusCode.Conflict, fourth.StatusCode);
        Assert.Equal("GOAL_LIMIT", await fourth.CodeAsync());
    }

    [Fact(DisplayName = "ใส่เป้าหมายรอบที่ยังไม่ถึง (ไม่ใช่รอบปัจจุบันหรือรอบถัดไป) ได้ 409 PERIOD_CLOSED")]
    public async Task GoalFarPeriodClosed()
    {
        var ake = await Factory.LoginAsync(SeedIds.Ake);
        var p = await ProgressAsync(ake, "NH-1001");

        var next = await ake.PostAsJsonAsync($"/api/periods/{Id(Period(p, 2))}/goals", Goal);
        var far = await ake.PostAsJsonAsync($"/api/periods/{Id(Period(p, 3))}/goals", Goal);

        Assert.Equal(HttpStatusCode.Created, next.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, far.StatusCode);
        Assert.Equal("PERIOD_CLOSED", await far.CodeAsync());
    }

    [Fact(DisplayName = "งานชิ้นแรกได้เฉพาะรอบ 1 รอบอื่นได้ 400 บอกช่อง isFirstTask")]
    public async Task FirstTaskOnlyPeriodOne()
    {
        var ake = await Factory.LoginAsync(SeedIds.Ake);
        var period2 = Id(Period(await ProgressAsync(ake, "NH-1001"), 2));

        var response = await ake.PostAsJsonAsync($"/api/periods/{period2}/goals",
            new { title = "ส่งโค้ดให้ทีมตรวจ", doneWhen = "มีคนตรวจแล้ว", isFirstTask = true });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(body.GetProperty("errors").TryGetProperty("isFirstTask", out _));
    }

    [Fact(DisplayName = "ตั้งเป้าหมายแล้ว first_goal กับ first_task เสร็จเอง ลบแล้วกลับเป็น todo")]
    public async Task GoalSyncsManagerTasks()
    {
        var ake = await Factory.LoginAsync(SeedIds.Ake);
        var period1 = Id(Period(await ProgressAsync(ake, "NH-1001"), 1));

        var created = await ake.PostAsJsonAsync($"/api/periods/{period1}/goals",
            new { title = "แก้หน้า login ให้ใช้บนมือถือได้", doneWhen = "Buddy ตรวจแล้ว", isFirstTask = true });
        var goalId = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString();
        Assert.Equal(ItemStatus.Done, await ManagerItemAsync("first_goal"));
        Assert.Equal(ItemStatus.Done, await ManagerItemAsync("first_task"));

        Assert.Equal(HttpStatusCode.NoContent, (await ake.DeleteAsync($"/api/goals/{goalId}")).StatusCode);
        Assert.Equal(ItemStatus.Todo, await ManagerItemAsync("first_goal"));
        Assert.Equal(ItemStatus.Todo, await ManagerItemAsync("first_task"));
    }

    [Fact(DisplayName = "ติ๊กงานชิ้นแรกข้อใหม่ ข้อเดิมไม่เป็นงานชิ้นแรกแล้ว")]
    public async Task FirstTaskMoves()
    {
        var ake = await Factory.LoginAsync(SeedIds.Ake);
        var period1 = Id(Period(await ProgressAsync(ake, "NH-1001"), 1));
        object First(string t) => new { title = t, doneWhen = "Buddy ตรวจแล้ว", isFirstTask = true };

        await ake.PostAsJsonAsync($"/api/periods/{period1}/goals", First("เป้าหมายข้อแรก"));
        await ake.PostAsJsonAsync($"/api/periods/{period1}/goals", First("เป้าหมายข้อสอง"));

        var goals = Period(await ProgressAsync(ake, "NH-1001"), 1).GetProperty("goals").EnumerateArray().ToList();
        Assert.Equal(["เป้าหมายข้อสอง"], goals.Where(g => g.GetProperty("isFirstTask").GetBoolean()).Select(g => g.GetProperty("title").GetString()));
    }

    [Fact(DisplayName = "adjust ไม่มีขั้นต่อไปได้ 400 บอกช่อง nextStep")]
    public async Task AdjustNeedsNextStep()
    {
        var ake = await Factory.LoginAsync(SeedIds.Ake);
        var period8 = Id(Period(await ProgressAsync(ake, "NH-0987"), 8));

        var response = await ake.PutAsJsonAsync($"/api/periods/{period8}/feedback",
            new { verdict = "adjust", message = "สรุปยังสั้นเกินไปสำหรับทีม", nextStep = (string?)null });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(body.GetProperty("errors").TryGetProperty("nextStep", out _));
    }

    [Fact(DisplayName = "แก้ฟีดแบ็กก่อนอ่านได้ หลังพนักงานใหม่อ่านแล้วได้ 409 FEEDBACK_LOCKED")]
    public async Task FeedbackLockedAfterRead()
    {
        var ake = await Factory.LoginAsync(SeedIds.Ake);
        var nat = await Factory.LoginAsync(SeedIds.NatUser);
        var period8 = Id(Period(await ProgressAsync(ake, "NH-0987"), 8));
        var feedback = new { verdict = "on_track", message = "สรุปผลทดสอบอ่านง่าย ทีมใช้ต่อได้", nextStep = (string?)null };

        Assert.Equal(HttpStatusCode.NoContent, (await ake.PutAsJsonAsync($"/api/periods/{period8}/feedback", feedback)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await ake.PutAsJsonAsync($"/api/periods/{period8}/feedback", feedback)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await nat.PostAsync($"/api/periods/{period8}/feedback/read", null)).StatusCode);
        var locked = await ake.PutAsJsonAsync($"/api/periods/{period8}/feedback", feedback);

        Assert.Equal(HttpStatusCode.Conflict, locked.StatusCode);
        Assert.Equal("FEEDBACK_LOCKED", await locked.CodeAsync());
    }

    [Fact(DisplayName = "หัวหน้าและ HR เปิดดูไม่นับว่าอ่าน อ่านซ้ำไม่เปลี่ยนวันที่อ่านครั้งแรก")]
    public async Task OnlyOwnerMarksRead()
    {
        var ake = await Factory.LoginAsync(SeedIds.Ake);
        var hr = await Factory.LoginAsync(SeedIds.Prae);
        var nat = await Factory.LoginAsync(SeedIds.NatUser);
        var period8 = Id(Period(await ProgressAsync(ake, "NH-0987"), 8));
        await ake.PutAsJsonAsync($"/api/periods/{period8}/feedback", new { verdict = "on_track", message = "สรุปผลทดสอบอ่านง่ายดี" });

        await ProgressAsync(ake, "NH-0987");
        await ProgressAsync(hr, "NH-0987");
        Assert.Equal(HttpStatusCode.Forbidden, (await ake.PostAsync($"/api/periods/{period8}/feedback/read", null)).StatusCode);
        Assert.Equal(JsonValueKind.Null, Period(await ProgressAsync(nat, "NH-0987"), 8).GetProperty("feedback").GetProperty("readOn").ValueKind);

        await nat.PostAsync($"/api/periods/{period8}/feedback/read", null);
        await AdvanceAsync(nat, "2027-01-14");
        await nat.PostAsync($"/api/periods/{period8}/feedback/read", null);

        Assert.Equal("2027-01-13", Period(await ProgressAsync(nat, "NH-0987"), 8).GetProperty("feedback").GetProperty("readOn").GetString());
    }

    [Fact(DisplayName = "HR ให้ฟีดแบ็กได้ 403 และปุ้ยดูความคืบหน้าของปาล์มได้ 404")]
    public async Task Permissions()
    {
        var ake = await Factory.LoginAsync(SeedIds.Ake);
        var hr = await Factory.LoginAsync(SeedIds.Prae);
        var pui = await Factory.LoginAsync(SeedIds.Pui);
        var period8 = Id(Period(await ProgressAsync(ake, "NH-0987"), 8));
        var palmId = (await Factory.NewHireAsync("NH-1001")).Id;

        var hrFeedback = await hr.PutAsJsonAsync($"/api/periods/{period8}/feedback", new { verdict = "on_track", message = "ข้อความจาก HR ทดสอบ" });
        var puiFeedback = await pui.PutAsJsonAsync($"/api/periods/{period8}/feedback", new { verdict = "on_track", message = "ข้อความจากปุ้ยทดสอบ" });

        Assert.Equal(HttpStatusCode.Forbidden, hrFeedback.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, puiFeedback.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await pui.GetAsync($"/api/new-hires/{palmId}/progress")).StatusCode);
    }

    [Fact(DisplayName = "day_90 ไม่กรอก Missing ได้ 400 กรอกแล้วบันทึกว่าคุยแล้ว")]
    public async Task Day90NeedsMissing()
    {
        var ake = await Factory.LoginAsync(SeedIds.Ake);
        var day90 = Id((await ProgressAsync(ake, "NH-0987")).GetProperty("milestones").EnumerateArray()
            .Single(m => m.GetProperty("kind").GetString() == "day_90"));

        var without = await ake.PutAsJsonAsync($"/api/milestones/{day90}", new { summary = "คุยเรื่องงานทดสอบอัตโนมัติ", missing = "" });
        var with = await ake.PutAsJsonAsync($"/api/milestones/{day90}",
            new { summary = "คุยเรื่องงานทดสอบอัตโนมัติ", missing = "ยังไม่เคยสอนคนอื่นใช้ชุดทดสอบ" });

        Assert.Equal(HttpStatusCode.BadRequest, without.StatusCode);
        Assert.True((await without.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").TryGetProperty("missing", out _));
        Assert.Equal(HttpStatusCode.NoContent, with.StatusCode);
        var saved = (await ProgressAsync(ake, "NH-0987")).GetProperty("milestones").EnumerateArray().Single(m => Id(m) == day90);
        Assert.Equal("2027-01-13", saved.GetProperty("heldOn").GetString());
    }

    [Fact(DisplayName = "บันทึกนัดก่อน 7 วันก่อนวันนัดได้ 409 MILESTONE_NOT_DUE")]
    public async Task MilestoneNotDue()
    {
        var ake = await Factory.LoginAsync(SeedIds.Ake);
        var nat = await ProgressAsync(ake, "NH-0987");
        var final = Id(nat.GetProperty("milestones").EnumerateArray().Single(m => m.GetProperty("kind").GetString() == "final"));
        var body = new { summary = "คุยสรุปช่วงทดลองงานแล้ว", missing = (string?)null };

        var early = await ake.PutAsJsonAsync($"/api/milestones/{final}", body);
        await AdvanceAsync(ake, "2027-01-28"); // final ของนัทคือ 4 ก.พ. เปิดให้บันทึก 28 ม.ค.
        var open = await ake.PutAsJsonAsync($"/api/milestones/{final}", body);

        Assert.Equal(HttpStatusCode.Conflict, early.StatusCode);
        Assert.Equal("MILESTONE_NOT_DUE", await early.CodeAsync());
        Assert.Equal(HttpStatusCode.NoContent, open.StatusCode);
    }

    [Fact(DisplayName = "ปาล์มเขียนอัปเดตก่อนเริ่มรอบได้ 409 PERIOD_NOT_STARTED วันที่ 18 ม.ค. เขียนได้และคุยครั้งแรก 22 ม.ค.")]
    public async Task PalmUpdate()
    {
        var palm = await Factory.LoginAsync(SeedIds.PalmUser);
        var p = await ProgressAsync(palm, "NH-1001");
        var period1 = Id(Period(p, 1));
        var update = new { finished = "ตั้งค่าเครื่องและอ่านคู่มือของทีมแล้ว", stuckWith = "" };

        var early = await palm.PutAsJsonAsync($"/api/periods/{period1}/update", update);
        await AdvanceAsync(palm, "2027-01-18");
        var onTime = await palm.PutAsJsonAsync($"/api/periods/{period1}/update", update);
        var after = await ProgressAsync(palm, "NH-1001");

        Assert.Equal("2027-01-22", p.GetProperty("firstFeedbackOn").GetString());
        Assert.Equal(HttpStatusCode.Conflict, early.StatusCode);
        Assert.Equal("PERIOD_NOT_STARTED", await early.CodeAsync());
        Assert.Equal(HttpStatusCode.NoContent, onTime.StatusCode);
        Assert.Equal(JsonValueKind.Null, Period(after, 1).GetProperty("update").GetProperty("stuckWith").ValueKind);
        Assert.Equal("period", after.GetProperty("nextTalk").GetProperty("kind").GetString());
        Assert.Equal("2027-01-22", after.GetProperty("nextTalk").GetProperty("on").GetString());
    }

    [Fact(DisplayName = "ให้ฟีดแบ็กรอบที่ยังไม่เริ่มได้ 409 PERIOD_NOT_STARTED และอัปเดตหลังได้ฟีดแบ็กได้ 409 PERIOD_CLOSED")]
    public async Task FeedbackAndUpdateTiming()
    {
        var ake = await Factory.LoginAsync(SeedIds.Ake);
        var nat = await Factory.LoginAsync(SeedIds.NatUser);
        var p = await ProgressAsync(ake, "NH-0987");

        var notStarted = await ake.PutAsJsonAsync($"/api/periods/{Id(Period(p, 10))}/feedback", new { verdict = "on_track", message = "ยังไม่ถึงรอบนี้เลย" });
        var closed = await nat.PutAsJsonAsync($"/api/periods/{Id(Period(p, 7))}/update", new { finished = "เขียนแก้ของรอบเก่าที่ได้ฟีดแบ็กแล้ว" });

        Assert.Equal("PERIOD_NOT_STARTED", await notStarted.CodeAsync());
        Assert.Equal("PERIOD_CLOSED", await closed.CodeAsync());
    }

    [Fact(DisplayName = "ตัวอย่างเป้าหมายของ Frontend รอบ 1 และตำแหน่งอื่นใช้แถว * รอบที่ไม่มีได้รายการว่าง")]
    public async Task Suggestions()
    {
        var ake = await Factory.LoginAsync(SeedIds.Ake);

        var frontend = await ake.GetFromJsonAsync<JsonElement>("/api/goal-suggestions?position=Frontend%20Developer&periodNo=1");
        var qa = await ake.GetFromJsonAsync<JsonElement>("/api/goal-suggestions?position=QA%20Tester&periodNo=1");
        var none = await ake.GetFromJsonAsync<JsonElement>("/api/goal-suggestions?position=QA%20Tester&periodNo=2");

        Assert.Equal(["แก้หน้า login ให้ใช้บนมือถือได้"], frontend.EnumerateArray().Select(s => s.GetProperty("title").GetString()));
        Assert.Equal(["อ่านคู่มืองานของทีม แล้วสรุปสิ่งที่ยังสงสัย"], qa.EnumerateArray().Select(s => s.GetProperty("title").GetString()));
        Assert.Empty(none.EnumerateArray());
    }
}
