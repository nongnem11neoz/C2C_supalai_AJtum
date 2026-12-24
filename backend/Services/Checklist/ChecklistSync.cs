using Backend.Common;
using Backend.Data;
using Backend.Models;
using Backend.Rules;
using Microsoft.EntityFrameworkCore;

namespace Backend.Services.Checklist;

/// <summary>
/// งานของหัวหน้ากดเองไม่ได้ ระบบดูจากข้อมูลจริงแทน หัวหน้าจะได้ไม่ต้องกดซ้ำ 2 ที่
/// ถ้าลบข้อมูลจนเงื่อนไขไม่ครบ งานกลับเป็น todo
/// </summary>
public sealed class ChecklistSync(AppDbContext db, IClock clock) : IChecklistSync
{
    public async Task SyncAutoItemsAsync(Guid newHireId)
    {
        var newHire = await db.NewHires
            .Include(n => n.ChecklistItems)
            .Include(n => n.Periods.Where(p => p.No == 1)).ThenInclude(p => p.Goals)
            .FirstOrDefaultAsync(n => n.Id == newHireId);
        if (newHire is null) return;

        var firstGoals = newHire.Periods.SelectMany(p => p.Goals).ToList();
        var today = clock.Today;
        foreach (var item in newHire.ChecklistItems.Where(i => i.CompletedBy != CompletedBy.Manual))
        {
            var met = item.CompletedBy switch
            {
                CompletedBy.Buddy => newHire.BuddyId is not null,
                CompletedBy.FirstGoal => firstGoals.Count > 0,
                CompletedBy.FirstTask => firstGoals.Any(g => g.IsFirstTask),
                _ => false,
            };
            if (met && item.Status != ItemStatus.Done)
            {
                item.Status = ItemStatus.Done;
                item.StartedOn ??= today;
                item.DoneOn = today;
            }
            else if (!met && item.Status != ItemStatus.Todo)
            {
                (item.Status, item.StartedOn, item.DoneOn, item.DoneById) = (ItemStatus.Todo, null, null, null);
            }
        }
        await db.SaveChangesAsync();
    }
}
