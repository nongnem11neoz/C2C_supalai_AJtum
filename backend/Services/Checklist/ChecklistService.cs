using Backend.Common;
using Backend.Data;
using Backend.DTOs.Checklist;
using Backend.Models;
using Backend.Rules;
using Backend.Services.NewHires;
using Microsoft.EntityFrameworkCore;

namespace Backend.Services.Checklist;

/// <summary>งานเตรียมรับพนักงานใหม่: HR ดูทุกงาน ฝ่ายดูและกดเฉพาะงานของฝ่ายตัวเอง</summary>
public sealed class ChecklistService(AppDbContext db, NewHireAccess access, CurrentUser current, IClock clock)
{
    /// <summary>งานทั้งหมดของพนักงานใหม่ 1 คน แยกตามฝ่าย (หน้าของ HR)</summary>
    public async Task<List<TaskGroup>> ForNewHireAsync(Guid newHireId)
    {
        var n = await access.GetAsync(newHireId, q => q.AsNoTracking().Include(x => x.ChecklistItems).Include(x => x.Documents));
        var today = clock.Today;
        return n.ChecklistItems
            .GroupBy(i => i.DepartmentCode)
            .OrderBy(g => InboxService.GroupOrder(g.Key))
            .Select(g => new TaskGroup(g.Key, Departments.NameOf(g.Key), g.OrderBy(i => i.SortOrder)
                .Select(i => TaskViews.ToView(i, n.ChecklistItems, n.Documents, today, CanEdit(i)))
                .ToList()))
            .ToList();
    }

    /// <summary>งานของฝ่ายตัวเอง ของพนักงานใหม่ทุกคน (ยกเว้นงานที่เสร็จแล้วของคนที่เริ่มงานแล้ว) เรียงตามวันที่ควรเริ่ม ฝ่ายไม่เห็นอีเมลและเบอร์โทร</summary>
    public async Task<List<DepartmentTask>> ForDepartmentAsync()
    {
        var department = current.DepartmentCode;
        var newHires = await db.NewHires.AsNoTracking()
            .Where(n => n.ChecklistItems.Any(i => i.DepartmentCode == department))
            .Include(n => n.ChecklistItems).Include(n => n.Documents)
            .ToListAsync();
        var today = clock.Today;
        return newHires
            // งานที่เสร็จแล้วของคนที่เริ่มงานไปแล้วไม่ต้องดูอีก ไม่งั้นหน้าจะยาวขึ้นเรื่อยๆ
            .SelectMany(n => n.ChecklistItems.Where(i => i.DepartmentCode == department && !(i.Status == ItemStatus.Done && n.StartDate <= today)).Select(i => new DepartmentTask(
                new DepartmentNewHire(n.Id, n.DisplayName, n.Position, n.StartDate),
                TaskViews.ToView(i, n.ChecklistItems, n.Documents, today, canEdit: true))))
            .OrderBy(t => t.Task.StartBy).ThenBy(t => t.NewHire.StartDate).ThenBy(t => t.Task.Code)
            .ToList();
    }

    public async Task ChangeStatusAsync(Guid taskId, ItemStatus status)
    {
        var item = await LoadEditableAsync(taskId);
        var newHire = await db.NewHires.AsNoTracking().Include(n => n.ChecklistItems).Include(n => n.Documents)
            .FirstAsync(n => n.Id == item.NewHireId);

        if (status != ItemStatus.Todo)
        {
            var waiting = TaskViews.Waiting(item, newHire.ChecklistItems, newHire.Documents);
            if (waiting.Count > 0)
            {
                var what = string.Join(" และ ", waiting.Select(w => w.IsDocument ? $"{w.Name}จาก{newHire.DisplayName}" : w.Name));
                throw new AppException(StatusCodes.Status409Conflict, "WAITING", $"ต้องรอ{what}ก่อน");
            }
        }

        var today = clock.Today;
        item.Status = status;
        switch (status)
        {
            case ItemStatus.Todo:
                (item.StartedOn, item.DoneOn, item.DoneById) = (null, null, null);
                break;
            case ItemStatus.InProgress:
                item.StartedOn ??= today;
                (item.DoneOn, item.DoneById) = (null, null);
                break;
            case ItemStatus.Done:
                // ข้ามจากยังไม่เริ่มไปเสร็จได้เลย ถือว่าเริ่มวันเดียวกับที่เสร็จ
                item.StartedOn ??= today;
                (item.DoneOn, item.DoneById) = (today, current.Id);
                break;
        }
        await db.SaveChangesAsync();
    }

    /// <summary>ฝ่ายจัดของชั่วคราวให้แล้ว ทำได้เฉพาะเมื่อ HR ขอทางแก้ไว้ (ยังต้องส่งของจริงตามมา)</summary>
    public async Task WorkaroundDoneAsync(Guid taskId)
    {
        var item = await LoadEditableAsync(taskId);
        if (item.WorkaroundName is null || item.WorkaroundRequestedOn is null)
            throw new AppException(StatusCodes.Status409Conflict, "WORKAROUND_NOT_REQUESTED", "HR ยังไม่ได้ขอทางแก้ของงานนี้");
        item.WorkaroundDoneOn ??= clock.Today;
        await db.SaveChangesAsync();
    }

    /// <summary>
    /// งานที่ผู้ใช้คนนี้กดได้: ฝ่ายกดเฉพาะงานของฝ่ายตัวเอง (งานฝ่ายอื่นตอบ 404 เหมือนไม่มีงานนี้)
    /// HR ดูได้ทุกงาน จึงตอบ 403 เมื่อกดงานที่ไม่ใช่ของฝ่าย HR งานของหัวหน้าระบบเปลี่ยนให้เอง
    /// </summary>
    private async Task<ChecklistItem> LoadEditableAsync(Guid taskId)
    {
        var item = await db.ChecklistItems.FirstOrDefaultAsync(i => i.Id == taskId) ?? throw AppErrors.NotFound();
        if (current.IsDepartment && item.DepartmentCode != current.DepartmentCode) throw AppErrors.NotFound();
        if (item.OwnerType == OwnerType.Manager)
            throw new AppException(StatusCodes.Status409Conflict, "AUTO_ITEM", "งานนี้ระบบเปลี่ยนสถานะให้เอง");
        if (current.IsHr && item.DepartmentCode != Departments.Hr)
            throw new AppException(StatusCodes.Status403Forbidden, "FORBIDDEN", "HR กดได้เฉพาะงานของฝ่าย HR");
        return item;
    }

    private bool CanEdit(ChecklistItem item) =>
        item.OwnerType == OwnerType.Department &&
        (current.IsHr ? item.DepartmentCode == Departments.Hr : item.DepartmentCode == current.DepartmentCode);
}
