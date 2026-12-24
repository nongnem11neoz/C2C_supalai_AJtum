using Backend.Common;
using Backend.Data;
using Backend.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend.Services.NewHires;

/// <summary>
/// ใครเห็นพนักงานใหม่คนไหน (SPEC ข้อ 6.2) ทุกฟีเจอร์ใช้ตัวนี้ จะได้ตรวจสิทธิ์เหมือนกันทั้งระบบ
/// HR เห็นทุกคน หัวหน้าเห็นเฉพาะลูกทีม พนักงานใหม่เห็นตัวเอง ฝ่ายไม่ได้เห็นผ่านตัวนี้ (ดูได้เฉพาะงานของฝ่าย)
/// </summary>
public sealed class NewHireAccess(AppDbContext db, CurrentUser current)
{
    public IQueryable<NewHire> Visible()
    {
        if (current.IsHr) return db.NewHires;
        if (current.IsManager) return db.NewHires.Where(n => n.ManagerId == current.Id);
        if (current.IsNewHire) return db.NewHires.Where(n => n.UserId == current.Id);
        return db.NewHires.Where(_ => false);
    }

    /// <summary>ไม่มีสิทธิ์ดูตอบ 404 เหมือนไม่มีคนนี้ จะได้ไม่บอกว่ามีคนนี้อยู่</summary>
    public async Task<NewHire> GetAsync(Guid id, Func<IQueryable<NewHire>, IQueryable<NewHire>>? include = null)
    {
        var query = include is null ? Visible() : include(Visible());
        return await query.FirstOrDefaultAsync(n => n.Id == id) ?? throw AppErrors.NotFound();
    }

    /// <summary>พนักงานใหม่ที่ล็อกอินอยู่</summary>
    public async Task<NewHire> MineAsync(Func<IQueryable<NewHire>, IQueryable<NewHire>>? include = null)
    {
        var query = include is null ? db.NewHires : include(db.NewHires);
        return await query.FirstOrDefaultAsync(n => n.UserId == current.Id) ?? throw AppErrors.NotFound();
    }
}
