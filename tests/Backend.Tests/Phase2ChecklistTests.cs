using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Backend.Data.Seed;
using Backend.Models;
using Backend.Rules;
using Microsoft.EntityFrameworkCore;

namespace Backend.Tests;

// SPEC ข้อ 14.2 Phase 2: งานเตรียมของ เอกสาร และสิทธิ์ของฝ่าย
public class Phase2ChecklistTests(ApiFactory factory) : ApiTestBase(factory)
{
    [Fact(DisplayName = "ฝ่ายแก้งานของฝ่ายอื่นได้ 404")]
    public async Task DepartmentEditsOtherDepartment()
    {
        var kong = await Factory.LoginAsync(SeedIds.Kong);
        var card = await Factory.TaskIdAsync("NH-1001", "card");

        var response = await kong.PostAsJsonAsync($"/api/tasks/{card}/status", new { status = "in_progress" });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact(DisplayName = "HR กดงานของฝ่ายอื่นได้ 403 แต่กดงานของฝ่าย HR ได้")]
    public async Task HrEditsOnlyHrTasks()
    {
        var hr = await Factory.LoginAsync(SeedIds.Prae);
        await hr.PostAsync($"/api/hr/inbox/{await Factory.MesaInboxIdAsync()}/accept", null);

        var email = await hr.PostAsJsonAsync($"/api/tasks/{await Factory.TaskIdAsync("NH-1002", "email")}/status", new { status = "done" });
        var orientation = await hr.PostAsJsonAsync($"/api/tasks/{await Factory.TaskIdAsync("NH-1002", "orientation")}/status", new { status = "done" });

        Assert.Equal(HttpStatusCode.Forbidden, email.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, orientation.StatusCode);
    }

    [Fact(DisplayName = "คำตอบของฝ่ายไม่มีอีเมลและเบอร์โทร")]
    public async Task DepartmentSeesNoContact()
    {
        var kong = await Factory.LoginAsync(SeedIds.Kong);

        var raw = await kong.GetStringAsync("/api/department/tasks");

        Assert.DoesNotContain("palm.t@example.com", raw);
        Assert.DoesNotContain("080-000-1001", raw);
        var tasks = JsonDocument.Parse(raw).RootElement;
        // ไม่มีช่องชื่อ email หรือ phone ในส่วนของพนักงานใหม่ (โค้ดงาน "email" คืองานเปิดอีเมล ไม่ใช่ข้อมูลติดต่อ)
        Assert.All(tasks.EnumerateArray(), t => Assert.DoesNotContain(t.GetProperty("newHire").EnumerateObject(),
            p => p.Name is "email" or "phone" or "contact"));
        Assert.All(tasks.EnumerateArray(), t => Assert.Equal("it", t.GetProperty("task").GetProperty("departmentCode").GetString()));
    }

    [Fact(DisplayName = "ก้องเห็นงานของปาล์ม 3 และของเมษา 3 หลังรับเมษา")]
    public async Task KongSeesThreeEach()
    {
        await (await Factory.LoginAsync(SeedIds.Prae)).PostAsync($"/api/hr/inbox/{await Factory.MesaInboxIdAsync()}/accept", null);
        var tasks = await (await Factory.LoginAsync(SeedIds.Kong)).GetFromJsonAsync<JsonElement>("/api/department/tasks");

        var byName = tasks.EnumerateArray().GroupBy(t => t.GetProperty("newHire").GetProperty("name").GetString())
            .ToDictionary(g => g.Key!, g => g.Count());
        Assert.Equal(3, byName["ปาล์ม"]);
        Assert.Equal(3, byName["เมษา"]);
    }

    [Fact(DisplayName = "งานที่รออยู่ได้ 409 WAITING พร้อมบอกว่ารออะไร")]
    public async Task WaitingTask()
    {
        var kong = await Factory.LoginAsync(SeedIds.Kong);

        var response = await kong.PostAsJsonAsync($"/api/tasks/{await Factory.TaskIdAsync("NH-1001", "access")}/status", new { status = "in_progress" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("WAITING", problem.GetProperty("code").GetString());
        Assert.Contains("เปิดอีเมลบริษัท", problem.GetProperty("title").GetString());
        Assert.Contains("เตรียมโน้ตบุ๊ก", problem.GetProperty("title").GetString());
    }

    [Fact(DisplayName = "งานหัวหน้าได้ 409 AUTO_ITEM")]
    public async Task AutoItem()
    {
        var hr = await Factory.LoginAsync(SeedIds.Prae);

        var response = await hr.PostAsJsonAsync($"/api/tasks/{await Factory.TaskIdAsync("NH-1001", "buddy")}/status", new { status = "done" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("AUTO_ITEM", await response.CodeAsync());
    }

    [Fact(DisplayName = "ปาล์มกดว่าส่งรูปถ่ายแล้ว นกเริ่มทำบัตรได้ทันที")]
    public async Task PhotoUnblocksCard()
    {
        var nok = await Factory.LoginAsync(SeedIds.Nok);
        var card = await Factory.TaskIdAsync("NH-1001", "card");
        var before = await nok.PostAsJsonAsync($"/api/tasks/{card}/status", new { status = "in_progress" });

        var palm = await Factory.LoginAsync(SeedIds.PalmUser);
        var submit = await palm.PutAsJsonAsync("/api/me/documents/photo", new { submitted = true });
        var after = await nok.PostAsJsonAsync($"/api/tasks/{card}/status", new { status = "in_progress" });

        Assert.Equal(HttpStatusCode.Conflict, before.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, submit.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, after.StatusCode);
    }

    [Fact(DisplayName = "ยกเลิกเอกสารหลังฝ่ายเริ่มใช้แล้วได้ 409 DOCUMENT_IN_USE")]
    public async Task DocumentInUse()
    {
        var palm = await Factory.LoginAsync(SeedIds.PalmUser);
        await palm.PutAsJsonAsync("/api/me/documents/photo", new { submitted = true });
        await (await Factory.LoginAsync(SeedIds.Nok)).PostAsJsonAsync($"/api/tasks/{await Factory.TaskIdAsync("NH-1001", "card")}/status", new { status = "in_progress" });

        var cancel = await palm.PutAsJsonAsync("/api/me/documents/photo", new { submitted = false });

        Assert.Equal(HttpStatusCode.Conflict, cancel.StatusCode);
        Assert.Equal("DOCUMENT_IN_USE", await cancel.CodeAsync());
    }

    [Fact(DisplayName = "ฝ่ายกดจัดของชั่วคราวทั้งที่ HR ยังไม่ขอได้ 409 WORKAROUND_NOT_REQUESTED")]
    public async Task WorkaroundNotRequested()
    {
        var kong = await Factory.LoginAsync(SeedIds.Kong);
        var notebook = await Factory.TaskIdAsync("NH-1001", "notebook");

        var response = await kong.PostAsync($"/api/tasks/{notebook}/workaround-done", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("WORKAROUND_NOT_REQUESTED", await response.CodeAsync());
    }

    [Fact(DisplayName = "HR ขอทางแก้แล้ว ฝ่ายกดจัดให้แล้วได้ และงานที่รออยู่เริ่มได้")]
    public async Task WorkaroundDoneUnblocks()
    {
        var notebook = await Factory.TaskIdAsync("NH-1001", "notebook");
        // API ขอทางแก้มาใน Phase 3 จึงใส่ในฐานข้อมูลตรงๆ
        await Factory.WithDbAsync(async db =>
        {
            var item = await db.ChecklistItems.SingleAsync(i => i.Id == notebook);
            item.WorkaroundRequestedOn = new(2027, 1, 13);
            await db.SaveChangesAsync();
        });
        var kong = await Factory.LoginAsync(SeedIds.Kong);

        var done = await kong.PostAsync($"/api/tasks/{notebook}/workaround-done", null);
        await kong.PostAsJsonAsync($"/api/tasks/{await Factory.TaskIdAsync("NH-1001", "email")}/status", new { status = "done" });
        var access = await kong.PostAsJsonAsync($"/api/tasks/{await Factory.TaskIdAsync("NH-1001", "access")}/status", new { status = "done" });

        Assert.Equal(HttpStatusCode.NoContent, done.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, access.StatusCode);
    }

    [Fact(DisplayName = "งานของปาล์มที่ควรเริ่ม 11 ม.ค. ขึ้นว่าเลยวันที่ควรเริ่ม")]
    public async Task LateTasks()
    {
        var palm = await Factory.NewHireAsync("NH-1001");
        var groups = await (await Factory.LoginAsync(SeedIds.Prae)).GetFromJsonAsync<JsonElement>($"/api/new-hires/{palm.Id}/tasks");

        var late = groups.EnumerateArray().SelectMany(g => g.GetProperty("tasks").EnumerateArray())
            .Where(t => t.GetProperty("isLate").GetBoolean()).Select(t => t.GetProperty("code").GetString()).OrderBy(c => c);
        Assert.Equal(["buddy", "card", "email", "payroll"], late);
    }

    [Fact(DisplayName = "เปลี่ยนกลับเป็น todo แล้วล้างวันที่เริ่มและวันที่เสร็จ")]
    public async Task BackToTodo()
    {
        var kong = await Factory.LoginAsync(SeedIds.Kong);
        var email = await Factory.TaskIdAsync("NH-1001", "email");
        await kong.PostAsJsonAsync($"/api/tasks/{email}/status", new { status = "done" });

        await kong.PostAsJsonAsync($"/api/tasks/{email}/status", new { status = "todo" });

        var item = await Factory.WithDbAsync(db => db.ChecklistItems.AsNoTracking().SingleAsync(i => i.Id == email));
        Assert.Equal((ItemStatus.Todo, (DateOnly?)null, (DateOnly?)null), (item.Status, item.StartedOn, item.DoneOn));
    }

    [Fact(DisplayName = "เลือก Buddy แล้วงาน buddy เสร็จเอง เอาออกแล้วกลับเป็น todo")]
    public async Task SyncBuddy()
    {
        var palm = await Factory.NewHireAsync("NH-1001");
        var sync = new Func<Guid?, Task<ItemStatus>>(async buddy => await Factory.WithDbAsync(async db =>
        {
            var n = await db.NewHires.SingleAsync(x => x.Id == palm.Id);
            n.BuddyId = buddy;
            await db.SaveChangesAsync();
            var checklist = new Backend.Services.Checklist.ChecklistSync(db, new FixedClock());
            await checklist.SyncAutoItemsAsync(palm.Id);
            return (await db.ChecklistItems.AsNoTracking().SingleAsync(i => i.NewHireId == palm.Id && i.TemplateCode == "buddy")).Status;
        }));

        Assert.Equal(ItemStatus.Done, await sync(SeedIds.Mint));
        Assert.Equal(ItemStatus.Todo, await sync(null));
    }

    [Fact(DisplayName = "เตรียมของให้เสร็จทั้งหมด ทำงานของฝ่ายและเอกสาร ไม่แตะงานของหัวหน้า")]
    public async Task FinishPreparation()
    {
        var palm = await Factory.NewHireAsync("NH-1001");
        var hr = await Factory.LoginAsync(SeedIds.Prae);

        var response = await hr.PostAsJsonAsync("/api/demo/finish-preparation", new { newHireId = palm.Id });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var n = await Factory.WithDbAsync(db => db.NewHires.AsNoTracking().Include(x => x.ChecklistItems).Include(x => x.Documents).SingleAsync(x => x.Id == palm.Id));
        Assert.All(n.Documents, d => Assert.NotNull(d.SubmittedOn));
        Assert.All(n.ChecklistItems.Where(i => i.OwnerType == OwnerType.Department), i => Assert.Equal(ItemStatus.Done, i.Status));
        Assert.All(n.ChecklistItems.Where(i => i.OwnerType == OwnerType.Manager), i => Assert.Equal(ItemStatus.Todo, i.Status));
    }

    private sealed class FixedClock : Backend.Common.IClock
    {
        public DateOnly Today => new(2027, 1, 13);
    }
}
