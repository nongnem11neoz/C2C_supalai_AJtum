using Backend.Common;
using Backend.Data;
using Backend.DTOs.NewHires;
using Backend.Models;
using Backend.Rules;
using Backend.Services.Alerts;
using Backend.Services.Checklist;
using Microsoft.EntityFrameworkCore;

namespace Backend.Services.NewHires;

/// <summary>HR ดูคนที่ Manpower ส่งมา ดูงานที่จะแตกก่อน แล้วกดรับเข้าระบบ</summary>
public sealed class InboxService(
    AppDbContext db, IClock clock, WorkdayCalendar cal, NewHireFactory factory, CurrentUser current,
    IChecklistSync checklistSync, IAlertEvaluator alerts)
{
    public async Task<List<InboxItemResponse>> PendingAsync()
    {
        var rows = await db.ManpowerInboxItems.AsNoTracking()
            .Where(i => i.AcceptedNewHireId == null)
            .OrderBy(i => i.StartDate).ThenBy(i => i.Id)
            .Join(db.Users, i => i.ManagerId, u => u.Id, (i, u) => new { Item = i, ManagerName = u.Name })
            .ToListAsync();
        return rows.Select(r => new InboxItemResponse(r.Item.Id, r.Item.RequestNo, FullName(r.Item), r.Item.Position,
            r.Item.TeamCode, r.ManagerName, r.Item.StartDate, r.Item.ReceivedOn)).ToList();
    }

    /// <summary>งานที่จะแตกถ้ากดรับ แยกตามฝ่าย พร้อมวันที่ควรเริ่ม ยังไม่บันทึกอะไร</summary>
    public async Task<InboxPreviewResponse> PreviewAsync(Guid id)
    {
        var item = await db.ManpowerInboxItems.AsNoTracking().FirstOrDefaultAsync(i => i.Id == id && i.AcceptedNewHireId == null)
            ?? throw AppErrors.NotFound();
        var templates = await db.ChecklistTemplates.AsNoTracking().Where(t => t.Track == item.Track).ToListAsync();
        var today = clock.Today;

        var groups = templates
            .GroupBy(t => t.DepartmentCode)
            .OrderBy(g => GroupOrder(g.Key))
            .Select(g => new PreviewGroup(g.Key, Departments.NameOf(g.Key), g.OrderBy(t => t.SortOrder).Select(t =>
            {
                var startBy = cal.WorkdaysBefore(item.StartDate, t.LeadWorkdays);
                return new PreviewTask(t.Code, t.Name, startBy, OnboardingTimeline.IsLate(startBy, ItemStatus.Todo, today));
            }).ToList()))
            .ToList();
        return new InboxPreviewResponse(item.Id, FullName(item), item.StartDate, groups);
    }

    /// <summary>
    /// สร้างทุกอย่างใน transaction เดียว ล็อกแถวใน inbox ก่อน กดรับพร้อมกัน 2 หน้าต่าง หน้าต่างที่สองจะรอ
    /// แล้วเห็นว่ารับไปแล้ว ถ้ายังหลุดมาได้ unique index ของ ManpowerExternalId จะกันไว้อีกชั้น
    /// </summary>
    public async Task<Guid> AcceptAsync(Guid id)
    {
        NewHire newHire;
        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            var item = (await db.ManpowerInboxItems
                .FromSql($"SELECT * FROM \"ManpowerInboxItems\" WHERE \"Id\" = {id} FOR UPDATE").ToListAsync())
                .FirstOrDefault() ?? throw AppErrors.NotFound();
            if (item.AcceptedNewHireId is not null) throw AlreadyAccepted();

            var user = new User
            {
                Id = Guid.CreateVersion7(), Name = item.FirstNameTh, FullName = FullName(item), Role = UserRole.NewHire,
                TeamCode = item.TeamCode, Position = item.Position, Contact = item.Email,
            };
            newHire = new NewHire
            {
                Id = Guid.CreateVersion7(), UserId = user.Id, ManpowerExternalId = item.ExternalId, RequestNo = item.RequestNo,
                FirstName = item.FirstNameTh, LastName = item.LastNameTh, Email = item.Email, Phone = item.Phone,
                EmploymentType = item.EmploymentType, Position = item.Position, TeamCode = item.TeamCode, Track = item.Track,
                ManagerId = item.ManagerId, StartDate = item.StartDate, AcceptedOn = clock.Today, AcceptedById = current.Id,
            };
            factory.Build(newHire,
                await db.ChecklistTemplates.AsNoTracking().ToListAsync(),
                await db.ScheduleTemplates.AsNoTracking().ToListAsync());

            db.Users.Add(user);
            db.NewHires.Add(newHire);
            item.AcceptedNewHireId = newHire.Id;
            try
            {
                await db.SaveChangesAsync();
            }
            catch (DbUpdateException e) when (AppErrors.IsUniqueViolation(e))
            {
                throw AlreadyAccepted();
            }
            await tx.CommitAsync();
        }

        await checklistSync.SyncAutoItemsAsync(newHire.Id);
        await alerts.EvaluateAsync(newHire.Id);
        return newHire.Id;
    }

    private static AppException AlreadyAccepted() => new(StatusCodes.Status409Conflict, "ALREADY_ACCEPTED", "รับคนนี้เข้าระบบแล้ว");

    private static string FullName(ManpowerInboxItem i) => $"{i.FirstNameTh} {i.LastNameTh}";

    /// <summary>ฝ่ายเรียงตามลำดับเดียวกันทุกหน้า งานของหัวหน้าอยู่ท้ายสุด</summary>
    public static int GroupOrder(string? departmentCode) =>
        departmentCode is null ? Departments.Order.Length : Array.IndexOf(Departments.Order, departmentCode);
}
