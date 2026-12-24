using Backend.Common;
using Backend.Data;
using Backend.DTOs.NewHires;
using Backend.Models;
using Backend.Rules;
using Backend.Services.DayOne;
using Microsoft.EntityFrameworkCore;

namespace Backend.Services.NewHires;

/// <summary>ข้อมูลพนักงานใหม่สำหรับตารางของ HR และหัวหน้า หน้ารายละเอียด และหน้าแรกของพนักงานใหม่</summary>
public sealed class NewHireQueries(AppDbContext db, NewHireAccess access, CurrentUser current, IClock clock,
    WorkdayCalendar cal, IDayOneSummary dayOne)
{
    public async Task<List<NewHireRow>> ListAsync()
    {
        var newHires = await access.Visible().AsNoTracking()
            .Include(n => n.ChecklistItems)
            .Include(n => n.Periods).ThenInclude(p => p.Update)
            .Include(n => n.Periods).ThenInclude(p => p.Feedback)
            .OrderBy(n => n.StartDate).ThenBy(n => n.Id)
            .ToListAsync();
        var buddies = await NamesAsync(newHires.Select(n => n.BuddyId));
        // ผลซ้อมวันแรกเป็นข้อมูลของ HR เท่านั้น หัวหน้าเห็นแค่ 3 อย่างที่ตัวเองต้องเตรียม
        var dayOneBriefs = current.IsHr ? await dayOne.GetAsync(newHires.Select(n => n.Id).ToList()) : null;
        var today = clock.Today;

        return newHires.Select(n =>
        {
            var currentNo = OnboardingTimeline.CurrentPeriodNo(n.Periods.Select(p => (p.No, p.StartsOn)), today);
            var latestFeedback = n.Periods.Where(p => p.Feedback is not null).MaxBy(p => p.No);
            var latestStuck = n.Periods.Where(p => !string.IsNullOrWhiteSpace(p.Update?.StuckWith)).MaxBy(p => p.No);
            return new NewHireRow(
                n.Id, n.DisplayName, $"{n.FirstName} {n.LastName}", n.Position, n.StartDate,
                ProbationPlanner.DayNo(n.StartDate, today), OnboardingTimeline.Stage(cal, n.StartDate, today),
                dayOneBriefs?.GetValueOrDefault(n.Id),
                n.BuddyId is { } b ? new PersonRef(b, buddies[b].Name) : null,
                currentNo, n.Periods.Single(p => p.No == currentNo).DueOn,
                latestFeedback is null ? null : new LatestFeedback(latestFeedback.No, latestFeedback.Feedback!.Verdict, latestFeedback.Feedback.GivenOn),
                latestStuck?.Update!.StuckWith,
                n.ChecklistItems.Count(i => i.OwnerType == OwnerType.Manager && i.Status == ItemStatus.Done));
        }).ToList();
    }

    public async Task<NewHireDetail> DetailAsync(Guid id)
    {
        var n = await access.GetAsync(id, q => q.AsNoTracking().Include(x => x.ChecklistItems));
        var people = await NamesAsync([n.ManagerId, n.BuddyId]);
        var today = clock.Today;
        var managerTasks = n.ChecklistItems
            .Where(i => i.OwnerType == OwnerType.Manager)
            .OrderBy(i => i.SortOrder)
            .Select(i => new ManagerTask(i.TemplateCode, i.Name, i.Status, i.StartBy, OnboardingTimeline.IsLate(i.StartBy, i.Status, today)))
            .ToList();

        return new NewHireDetail(
            n.Id, n.DisplayName, $"{n.FirstName} {n.LastName}", n.Position, n.TeamCode, n.Email, n.Phone,
            ToContact(people[n.ManagerId]), n.BuddyId is { } b ? ToContact(people[b]) : null,
            n.StartDate, ProbationPlanner.DayNo(n.StartDate, today), OnboardingTimeline.Stage(cal, n.StartDate, today),
            today >= n.StartDate, managerTasks);
    }

    public async Task<MeHomeResponse> MeHomeAsync()
    {
        var n = await access.MineAsync(q => q.AsNoTracking().Include(x => x.ChecklistItems));
        var today = clock.Today;
        var departmentTasks = n.ChecklistItems.Where(i => i.OwnerType == OwnerType.Department).ToList();
        return new MeHomeResponse(
            n.DisplayName, n.StartDate, OnboardingTimeline.Stage(cal, n.StartDate, today),
            ProbationPlanner.DayNo(n.StartDate, today),
            Math.Max(0, n.StartDate.DayNumber - today.DayNumber),
            departmentTasks.Count(i => i.Status == ItemStatus.Done), departmentTasks.Count);
    }

    private async Task<Dictionary<Guid, User>> NamesAsync(IEnumerable<Guid?> ids)
    {
        var wanted = ids.OfType<Guid>().Distinct().ToList();
        return await db.Users.AsNoTracking().Where(u => wanted.Contains(u.Id)).ToDictionaryAsync(u => u.Id);
    }

    private static ContactRef ToContact(User u) => new(u.Id, u.Name, u.Contact);
}
