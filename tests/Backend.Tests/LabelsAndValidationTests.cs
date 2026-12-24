using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Backend.Data.Seed;

namespace Backend.Tests;

// error 400 ที่ .NET ตอบเองต้องเป็นภาษาไทย และข้อความบอกฝ่ายหรือทีมของผู้ใช้มาจาก API
public class LabelsAndValidationTests(ApiFactory factory) : ApiTestBase(factory)
{
    [Fact(DisplayName = "ข้อมูลไม่ผ่าน [Required] ได้ 400 title ภาษาไทย และยังมี errors รายช่อง")]
    public async Task ValidationTitleIsThai()
    {
        var hr = await Factory.LoginAsync(SeedIds.Prae);
        var palm = await Factory.NewHireAsync("NH-1001");

        var response = await hr.PostAsJsonAsync($"/api/new-hires/{palm.Id}/document-reminder", new { });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("ข้อมูลไม่ถูกต้อง", problem.GetProperty("title").GetString());
        Assert.Equal(400, problem.GetProperty("status").GetInt32());
        Assert.True(problem.GetProperty("errors").TryGetProperty("Code", out _));
    }

    [Fact(DisplayName = "ส่ง startDate ที่อ่านไม่ได้ได้ 400 title ภาษาไทย")]
    public async Task BadQueryTitleIsThai()
    {
        var hr = await Factory.LoginAsync(SeedIds.Prae);
        var palm = await Factory.NewHireAsync("NH-1001");

        var response = await hr.GetAsync($"/api/new-hires/{palm.Id}/day-one?startDate=null");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("ข้อมูลไม่ถูกต้อง", problem.GetProperty("title").GetString());
        Assert.True(problem.TryGetProperty("errors", out _));
    }

    [Fact(DisplayName = "รายชื่อล็อกอินบอกฝ่ายและทีม")]
    public async Task MockUserLabels()
    {
        var groups = await Factory.CreateClient().GetFromJsonAsync<JsonElement>("/api/auth/mock-users");

        var labels = groups.EnumerateArray().SelectMany(g => g.GetProperty("users").EnumerateArray())
            .Select(u => u.GetProperty("label").GetString()).ToList();
        Assert.Contains("ก้อง (ฝ่าย IT)", labels);
        Assert.Contains("นก (ฝ่ายธุรการ)", labels);
        Assert.Contains("ฝน (ฝ่ายการเงิน)", labels);
        Assert.Contains("เอก (หัวหน้าทีมเว็บ)", labels);
        Assert.Contains("ปุ้ย (หัวหน้าทีมข้อมูล)", labels);
    }

    [Fact(DisplayName = "/me ของฝ่ายมีชื่อฝ่ายและข้อความบอกฝ่าย")]
    public async Task MeHasDepartment()
    {
        var me = await (await Factory.LoginAsync(SeedIds.Kong)).GetFromJsonAsync<JsonElement>("/api/me");

        Assert.Equal("ฝ่าย IT", me.GetProperty("departmentName").GetString());
        Assert.Equal("ก้อง (ฝ่าย IT)", me.GetProperty("label").GetString());
    }
}
