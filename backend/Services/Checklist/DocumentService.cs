using Backend.Common;
using Backend.Data;
using Backend.DTOs.Checklist;
using Backend.Models;
using Backend.Rules;
using Backend.Services.NewHires;
using Microsoft.EntityFrameworkCore;

namespace Backend.Services.Checklist;

/// <summary>เอกสาร 8 รายการของพนักงานใหม่ ต้นแบบนี้ไม่รับไฟล์จริง กดได้แค่ว่าส่งแล้วหรือยกเลิก</summary>
public sealed class DocumentService(AppDbContext db, NewHireAccess access, IClock clock)
{
    public async Task<List<DocumentView>> MineAsync()
    {
        var n = await access.MineAsync(q => q.AsNoTracking().Include(x => x.Documents).Include(x => x.ChecklistItems));
        var order = DocumentCatalog.All.Select(d => d.Code).ToList();
        return n.Documents
            .OrderBy(d => order.IndexOf(d.Code))
            .Select(d => new DocumentView(d.Code, DocumentCatalog.NameOf(d.Code), d.SubmittedOn, d.RemindedOn, InUse(n, d.Code)))
            .ToList();
    }

    public async Task SetAsync(string code, bool submitted)
    {
        var n = await access.MineAsync(q => q.Include(x => x.Documents).Include(x => x.ChecklistItems));
        var doc = n.Documents.FirstOrDefault(d => d.Code == code) ?? throw AppErrors.NotFound();

        if (submitted)
        {
            doc.SubmittedOn ??= clock.Today;
        }
        else if (doc.SubmittedOn is not null)
        {
            // ยกเลิกได้จนกว่าฝ่ายจะเริ่มทำงานที่ใช้เอกสารนี้ หลังจากนั้นฝ่ายใช้เอกสารไปแล้ว
            if (InUse(n, code))
                throw new AppException(StatusCodes.Status409Conflict, "DOCUMENT_IN_USE", "ฝ่ายที่เกี่ยวข้องเริ่มใช้เอกสารนี้แล้ว");
            doc.SubmittedOn = null;
        }
        await db.SaveChangesAsync();
    }

    private static bool InUse(NewHire n, string code) =>
        n.ChecklistItems.Any(i => i.RequiresDocument == code && i.Status != ItemStatus.Todo);
}
