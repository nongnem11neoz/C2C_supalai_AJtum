using System.Net.Http.Json;
using System.Text.Json;
using Backend.Data;
using Backend.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Backend.Tests;

/// <summary>ตัวช่วยของเทสต์ API: อ่านหรือเขียนฐานข้อมูลเทสต์ตรงๆ และอ่านคำตอบ error</summary>
public static class TestData
{
    public static async Task<T> WithDbAsync<T>(this ApiFactory factory, Func<AppDbContext, Task<T>> work)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await work(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    public static Task WithDbAsync(this ApiFactory factory, Func<AppDbContext, Task> work) =>
        factory.WithDbAsync(async db => { await work(db); return true; });

    public static Task<NewHire> NewHireAsync(this ApiFactory factory, string externalId) =>
        factory.WithDbAsync(db => db.NewHires.AsNoTracking().SingleAsync(n => n.ManpowerExternalId == externalId));

    public static Task<Guid> TaskIdAsync(this ApiFactory factory, string externalId, string code) =>
        factory.WithDbAsync(db => db.ChecklistItems
            .Where(i => i.TemplateCode == code && db.NewHires.Any(n => n.Id == i.NewHireId && n.ManpowerExternalId == externalId))
            .Select(i => i.Id).SingleAsync());

    public static Task<Guid> MesaInboxIdAsync(this ApiFactory factory) =>
        factory.WithDbAsync(db => db.ManpowerInboxItems.Where(i => i.ExternalId == "NH-1002").Select(i => i.Id).SingleAsync());

    public static async Task<string?> CodeAsync(this HttpResponseMessage response)
    {
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return body.TryGetProperty("code", out var code) ? code.GetString() : null;
    }
}
