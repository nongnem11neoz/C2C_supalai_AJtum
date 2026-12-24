using Backend.Common;
using Backend.Data;
using Backend.DTOs.People;
using Backend.Models;
using Backend.Services.Alerts;
using Backend.Services.Checklist;
using Backend.Services.NewHires;
using Microsoft.EntityFrameworkCore;

namespace Backend.Services.People;

/// <summary>เลือกหรือเปลี่ยน Buddy ใช้ได้ทั้ง HR และหัวหน้า (หัวหน้าเฉพาะลูกทีมตัวเอง ตรวจด้วย NewHireAccess)</summary>
public sealed class BuddyService(AppDbContext db, NewHireAccess access, IClock clock, IChecklistSync checklist, IAlertEvaluator alerts)
{
    private static AppException Invalid() => new(StatusCodes.Status400BadRequest, "BUDDY_INVALID", "เลือกคนนี้เป็น Buddy ไม่ได้");
    private static AppException Full() => new(StatusCodes.Status409Conflict, "BUDDY_FULL", "คนนี้ดูแลครบ 2 คนแล้ว");

    /// <summary>พนักงานทีมเดียวกันทุกคน รวมคนที่ครบแล้ว (หน้าเว็บแสดงแต่กดไม่ได้) จะได้เห็นว่าทำไมเลือกไม่ได้</summary>
    public async Task<List<BuddyCandidate>> CandidatesAsync(Guid newHireId)
    {
        var n = await access.GetAsync(newHireId, q => q.AsNoTracking());
        var people = await db.Users.AsNoTracking()
            .Where(u => u.Role == UserRole.Employee && u.TeamCode == n.TeamCode && u.Id != n.ManagerId)
            .OrderBy(u => u.Name)
            .ToListAsync();
        var counts = await ActiveCountsAsync(people.Select(u => u.Id).ToList(), n.Id);

        return people.Select(u =>
        {
            var count = counts.GetValueOrDefault(u.Id);
            return new BuddyCandidate(u.Id, u.Name, u.Position, Teams.NameOf(u.TeamCode), u.Contact, count,
                PeopleRules.IsFull(count), u.Id == n.BuddyId);
        }).ToList();
    }

    public async Task SetAsync(Guid newHireId, Guid userId)
    {
        var n = await access.GetAsync(newHireId);
        // เลือกคนเดิมซ้ำ ไม่ต้องทำอะไร และไม่ถือว่าเต็ม
        if (n.BuddyId == userId) return;

        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            // ล็อกแถวของคนที่ถูกเลือก ถ้า 2 คนเลือกคนเดียวกันพร้อมกัน อีกคนต้องรอแล้วนับใหม่ จึงไม่เกิน 2
            var buddy = (await db.Users.FromSql($"SELECT * FROM \"Users\" WHERE \"Id\" = {userId} FOR UPDATE").ToListAsync())
                .FirstOrDefault();
            if (buddy is null || !PeopleRules.CanBeBuddy(buddy, n)) throw Invalid();

            var counts = await ActiveCountsAsync([userId], n.Id);
            if (PeopleRules.IsFull(counts.GetValueOrDefault(userId))) throw Full();

            n.BuddyId = userId;
            await db.SaveChangesAsync();
            await tx.CommitAsync();
        }
        // งานของหัวหน้า "เลือก Buddy" เสร็จเองตามข้อมูลจริง และคิดแจ้งเตือน no_buddy ใหม่ (Phase 6)
        await checklist.SyncAutoItemsAsync(n.Id);
        await alerts.EvaluateAsync(n.Id);
    }

    /// <summary>จำนวนพนักงานใหม่ที่ยังไม่เกินวันที่ 119 ที่แต่ละคนดูแลอยู่ ไม่นับคนที่กำลังเลือกให้ (exceptNewHireId)</summary>
    private async Task<Dictionary<Guid, int>> ActiveCountsAsync(List<Guid> userIds, Guid exceptNewHireId)
    {
        var rows = await db.NewHires.AsNoTracking()
            .Where(x => x.BuddyId != null && userIds.Contains(x.BuddyId.Value) && x.Id != exceptNewHireId)
            .Select(x => new { BuddyId = x.BuddyId!.Value, x.StartDate })
            .ToListAsync();
        var today = clock.Today;
        return rows.Where(r => PeopleRules.IsActiveLoad(r.StartDate, today))
            .GroupBy(r => r.BuddyId).ToDictionary(g => g.Key, g => g.Count());
    }
}
