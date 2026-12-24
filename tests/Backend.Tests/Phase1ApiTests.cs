using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Backend.Data.Seed;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;

namespace Backend.Tests;

// SPEC ข้อ 14.2 Phase 1
public class Phase1ApiTests(ApiFactory factory) : ApiTestBase(factory)
{
    [Fact(DisplayName = "ไม่ล็อกอินเรียก /me ได้ 401")]
    public async Task MeWithoutLogin()
    {
        var response = await Factory.CreateClient().GetAsync("/api/me");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact(DisplayName = "ปิด Demo:Enabled แล้วล็อกอินจำลองได้ 404")]
    public async Task MockLoginWhenDemoDisabled()
    {
        using var noDemo = Factory.WithWebHostBuilder(b => b.ConfigureAppConfiguration((_, config) =>
            config.AddInMemoryCollection(new Dictionary<string, string?> { ["Demo:Enabled"] = "false" })));
        var client = noDemo.CreateClient();

        var login = await client.PostAsJsonAsync("/api/auth/mock-login", new { userId = SeedIds.Prae });
        var users = await client.GetAsync("/api/auth/mock-users");

        Assert.Equal(HttpStatusCode.NotFound, login.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, users.StatusCode);
    }

    [Fact(DisplayName = "เลื่อนวันย้อนหลังได้ 400 DEMO_BACKWARD")]
    public async Task AdvanceBackward()
    {
        var client = await Factory.LoginAsync(SeedIds.Prae);

        var response = await client.PostAsJsonAsync("/api/demo/advance", new { date = "2027-01-12" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("DEMO_BACKWARD", problem.GetProperty("code").GetString());
    }

    [Fact(DisplayName = "เลื่อนวันไปข้างหน้าแล้ว /me บอกวันใหม่")]
    public async Task AdvanceForward()
    {
        var client = await Factory.LoginAsync(SeedIds.Prae);

        var response = await client.PostAsJsonAsync("/api/demo/advance", new { date = "2027-01-18" });
        var me = await client.GetFromJsonAsync<JsonElement>("/api/me");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal("2027-01-18", me.GetProperty("today").GetString());
    }

    [Fact(DisplayName = "เริ่มเดโมใหม่แล้ว cookie เดิมยังใช้ได้ และวันกลับเป็น 13 ม.ค.")]
    public async Task ResetKeepsCookie()
    {
        var client = await Factory.LoginAsync(SeedIds.Prae);
        await client.PostAsJsonAsync("/api/demo/advance", new { date = "2027-01-25" });

        var reset = await client.PostAsync("/api/demo/reset", null);
        var me = await client.GetAsync("/api/me");

        Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        var body = await me.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("แพร", body.GetProperty("name").GetString());
        Assert.Equal("2027-01-13", body.GetProperty("today").GetString());
    }

    [Fact(DisplayName = "หน้า login มีผู้ใช้ 8 คน ไม่มีบทบาท employee")]
    public async Task MockUsers()
    {
        var groups = await Factory.CreateClient().GetFromJsonAsync<JsonElement>("/api/auth/mock-users");

        var users = groups.EnumerateArray().SelectMany(g => g.GetProperty("users").EnumerateArray()).ToList();
        Assert.Equal(8, users.Count);
        Assert.DoesNotContain(groups.EnumerateArray(), g => g.GetProperty("role").GetString() == "employee");
    }
}
