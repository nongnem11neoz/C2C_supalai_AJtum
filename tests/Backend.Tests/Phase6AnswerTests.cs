using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Backend.Data.Seed;
using Backend.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend.Tests;

// Phase 6 ส่วนเพิ่ม: แจ้งพนักงานใหม่เมื่อ HR ตอบเรื่อง "ไม่มีคนให้ถาม" แล้ว (AnswerReadOn)
public class Phase6AnswerTests(ApiFactory factory) : ApiTestBase(factory)
{
    private const string Answer = "ติดต่อแพรได้เลย ทุกวันทำการ";

    private static JsonElement Topic(JsonElement people, int index) => people.GetProperty("topics")[index];

    /// <summary>ปาล์มส่งเรื่องหัวข้อที่ 8 แล้วแพรตอบ คืน id ของเรื่องนั้น</summary>
    private async Task<(HttpClient Palm, Guid AskId)> AnsweredAsync()
    {
        var hr = await Factory.LoginAsync(SeedIds.Prae);
        var palm = await Factory.LoginAsync(SeedIds.PalmUser);
        var topicId = Topic(await palm.GetFromJsonAsync<JsonElement>("/api/me/people"), 7).GetProperty("id").GetGuid();
        await palm.PostAsJsonAsync("/api/me/no-one-to-ask", new { helpTopicId = topicId, note = "อยากปรึกษาเรื่องงาน" });
        var askId = await Factory.WithDbAsync(db => db.Alerts.Where(a => a.Type == AlertType.NoOneToAsk).Select(a => a.Id).SingleAsync());
        Assert.Equal(HttpStatusCode.NoContent, (await hr.PostAsJsonAsync($"/api/alerts/{askId}/resolve", new { note = Answer })).StatusCode);
        return (palm, askId);
    }

    [Fact(DisplayName = "HR ตอบแล้วปาล์มเห็นว่ายังไม่ได้อ่าน บันทึกว่าอ่านแล้วหาย เรียกซ้ำได้")]
    public async Task UnreadThenRead()
    {
        var (palm, askId) = await AnsweredAsync();

        var before = Topic(await palm.GetFromJsonAsync<JsonElement>("/api/me/people"), 7).GetProperty("lastAnswered");
        var read = await palm.PostAsync($"/api/me/no-one-to-ask/{askId}/read", null);
        var again = await palm.PostAsync($"/api/me/no-one-to-ask/{askId}/read", null);
        var after = Topic(await palm.GetFromJsonAsync<JsonElement>("/api/me/people"), 7).GetProperty("lastAnswered");

        Assert.Equal(askId, before.GetProperty("id").GetGuid());
        Assert.Equal(Answer, before.GetProperty("answer").GetString());
        Assert.Equal(JsonValueKind.Null, before.GetProperty("answerReadOn").ValueKind);
        Assert.Equal(HttpStatusCode.NoContent, read.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, again.StatusCode);
        Assert.Equal("2027-01-13", after.GetProperty("answerReadOn").GetString());
    }

    [Fact(DisplayName = "นัทไม่เห็นคำตอบของปาล์มและบันทึกแทนไม่ได้ (404) บทบาทอื่นได้ 403")]
    public async Task OthersCannotSeeOrMark()
    {
        var (_, askId) = await AnsweredAsync();
        var nat = await Factory.LoginAsync(SeedIds.NatUser);

        var natPeople = await nat.GetStringAsync("/api/me/people");
        var natMark = await nat.PostAsync($"/api/me/no-one-to-ask/{askId}/read", null);

        Assert.DoesNotContain(Answer, natPeople);
        Assert.DoesNotContain(askId.ToString(), natPeople);
        Assert.Equal(HttpStatusCode.NotFound, natMark.StatusCode);
        Assert.Null(await Factory.WithDbAsync(db => db.Alerts.Where(a => a.Id == askId).Select(a => a.AnswerReadOn).SingleAsync()));
        foreach (var user in new[] { SeedIds.Ake, SeedIds.Kong, SeedIds.Prae })
        {
            var client = await Factory.LoginAsync(user);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsync($"/api/me/no-one-to-ask/{askId}/read", null)).StatusCode);
        }
        var ake = await (await Factory.LoginAsync(SeedIds.Ake)).GetStringAsync("/api/alerts");
        Assert.DoesNotContain("answerReadOn", ake);
        Assert.DoesNotContain(Answer, ake);
    }

    [Fact(DisplayName = "เรื่องที่ HR ยังไม่ตอบ บันทึกว่าอ่านแล้วไม่ได้ (404)")]
    public async Task PendingCannotBeRead()
    {
        var palm = await Factory.LoginAsync(SeedIds.PalmUser);
        var topicId = Topic(await palm.GetFromJsonAsync<JsonElement>("/api/me/people"), 3).GetProperty("id").GetGuid();
        await palm.PostAsJsonAsync("/api/me/no-one-to-ask", new { helpTopicId = topicId, note = (string?)null });
        var pendingId = Topic(await palm.GetFromJsonAsync<JsonElement>("/api/me/people"), 3).GetProperty("pending").GetProperty("id").GetGuid();

        Assert.Equal(HttpStatusCode.NotFound, (await palm.PostAsync($"/api/me/no-one-to-ask/{pendingId}/read", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await palm.PostAsync($"/api/me/no-one-to-ask/{Guid.NewGuid()}/read", null)).StatusCode);
    }

    [Fact(DisplayName = "เริ่มเดโมใหม่แล้วไม่มีคำตอบค้าง")]
    public async Task ResetClears()
    {
        var (palm, _) = await AnsweredAsync();
        var hr = await Factory.LoginAsync(SeedIds.Prae);

        Assert.Equal(HttpStatusCode.NoContent, (await hr.PostAsync("/api/demo/reset", null)).StatusCode);

        var palmAgain = await Factory.LoginAsync(SeedIds.PalmUser);
        var topics = (await palmAgain.GetFromJsonAsync<JsonElement>("/api/me/people")).GetProperty("topics").EnumerateArray();
        Assert.All(topics, t => Assert.Equal(JsonValueKind.Null, t.GetProperty("lastAnswered").ValueKind));
        Assert.Equal(0, await Factory.WithDbAsync(db => db.Alerts.CountAsync(a => a.Type == AlertType.NoOneToAsk)));
    }
}
