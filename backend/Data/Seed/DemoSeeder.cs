using Backend.Common;
using Backend.Services.NewHires;
using Microsoft.EntityFrameworkCore;

namespace Backend.Data.Seed;

/// <summary>ใส่ข้อมูลตั้งต้นของเดโม ใช้ทั้งตอนเปิด API ครั้งแรก ตอนกด "เริ่มเดโมใหม่" และก่อนแต่ละเทสต์</summary>
public static class DemoSeeder
{
    public static async Task SeedAsync(AppDbContext db, NewHireFactory factory)
    {
        var checklist = SeedTemplates.Checklist();
        var schedule = SeedTemplates.Schedule();

        db.Users.AddRange(SeedPeople.Users());
        db.ChecklistTemplates.AddRange(checklist);
        db.ScheduleTemplates.AddRange(schedule);
        db.GoalSuggestions.AddRange(SeedContent.GoalSuggestions());
        db.HelpTopics.AddRange(SeedContent.HelpTopics());
        db.Prizes.AddRange(SeedContent.Prizes());
        db.ManpowerInboxItems.AddRange(SeedPeople.Inbox());

        // ปาล์มกับนัทสร้างด้วย NewHireFactory ตัวเดียวกับตอน HR กดรับ แล้วค่อยใส่สถานะตั้งต้น
        var (palm, nat) = (SeedPeople.Palm(), SeedPeople.Nat());
        factory.Build(palm, checklist, schedule);
        factory.Build(nat, checklist, schedule);
        SeedHistory.Palm(palm);
        SeedHistory.Nat(nat);
        db.NewHires.AddRange(palm, nat);

        await db.SetSettingAsync(DemoClock.SettingKey, IsoDate.Format(DemoClock.InitialToday));
        await db.SaveChangesAsync();
    }

    /// <summary>ล้างทุกตารางแล้วใส่ข้อมูลตั้งต้นใหม่ใน transaction เดียว ถ้าพังกลางทางข้อมูลเดิมยังอยู่</summary>
    public static async Task ResetAsync(AppDbContext db, NewHireFactory factory)
    {
        var tables = db.Model.GetEntityTypes().Select(t => $"\"{t.GetTableName()}\"").Distinct();
        await using var tx = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlRawAsync($"TRUNCATE {string.Join(", ", tables)} CASCADE");
        db.ChangeTracker.Clear();
        await SeedAsync(db, factory);
        await tx.CommitAsync();
    }

    /// <summary>โหมด Development: สร้างตารางที่ยังไม่มี และใส่ข้อมูลตัวอย่างถ้าฐานข้อมูลยังว่าง</summary>
    public static async Task InitializeAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
        if (!await db.Users.AnyAsync()) await SeedAsync(db, scope.ServiceProvider.GetRequiredService<NewHireFactory>());
    }
}
