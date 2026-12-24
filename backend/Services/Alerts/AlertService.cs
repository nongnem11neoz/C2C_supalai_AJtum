using Backend.Common;
using Backend.Data;
using Backend.DTOs.Alerts;
using Backend.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend.Services.Alerts;

/// <summary>อ่านแจ้งเตือนของคนที่ล็อกอิน และให้ HR ปิดเรื่อง "ไม่มีคนให้ถาม"</summary>
public sealed class AlertService(AppDbContext db, CurrentUser current, IClock clock)
{
    public const int NoteMin = 5, NoteMax = 300;

    /// <summary>HR: แจ้งเตือนที่ส่งถึง HR ทุกคน เรียงเรื่องที่รอนานสุดก่อน</summary>
    public async Task<List<HrAlertView>> HrListAsync() =>
        await (from a in db.Alerts.AsNoTracking()
               join n in db.NewHires on a.NewHireId equals n.Id
               join t in db.HelpTopics on a.HelpTopicId equals t.Id into topics
               from t in topics.DefaultIfEmpty()
               where a.ResolvedOn == null && a.RecipientRole == UserRole.Hr
               orderby a.CreatedOn, a.Id
               select new HrAlertView(a.Id, a.Type, n.Id, n.Nickname ?? n.FirstName, a.Title, a.Suggestion, a.CreatedOn,
                   t == null ? null : t.Title, a.PrivateNote))
            .ToListAsync();

    /// <summary>
    /// หัวหน้า: เฉพาะแจ้งเตือนที่ส่งถึงหัวหน้า ของลูกทีมตัวเองตอนนี้ (กรองด้วย ManagerId ปัจจุบัน ตรงกับสิทธิ์ที่ใช้ทุกที่)
    /// กรองชนิดซ้ำอีกชั้นที่ API ไม่พึ่งหน้าเว็บ no_one_to_ask จึงไม่มีทางหลุดมาที่นี่
    /// </summary>
    public async Task<List<ManagerAlertView>> ManagerListAsync() =>
        await (from a in db.Alerts.AsNoTracking()
               join n in db.NewHires on a.NewHireId equals n.Id
               where a.ResolvedOn == null && a.RecipientRole == UserRole.Manager && a.Type == AlertType.FeedbackOverdue
                     && n.ManagerId == current.Id
               orderby a.CreatedOn, a.Id
               select new ManagerAlertView(a.Id, a.Type, n.Id, n.Nickname ?? n.FirstName, a.Title, a.Suggestion, a.CreatedOn))
            .ToListAsync();

    /// <summary>ปิดได้เฉพาะ no_one_to_ask ข้อความนี้พนักงานใหม่จะเห็นในหน้า "เรื่องนี้ถามใคร"</summary>
    public async Task ResolveAsync(Guid id, string? note)
    {
        var text = note?.Trim() ?? "";
        if (text.Length is < NoteMin or > NoteMax)
            throw AppException.Field("note", $"เขียนคำตอบ {NoteMin}–{NoteMax} ตัวอักษร");

        await using var tx = await db.Database.BeginTransactionAsync();
        // ล็อกแถวก่อนตรวจ HR 2 คนกดปิดพร้อมกันจะได้ไม่เขียนทับคำตอบของกันและกัน
        var alert = (await db.Alerts.FromSql($"SELECT * FROM \"Alerts\" WHERE \"Id\" = {id} FOR UPDATE").ToListAsync())
            .FirstOrDefault();
        if (alert is null || alert.RecipientRole != UserRole.Hr) throw AppErrors.NotFound();
        if (alert.Type != AlertType.NoOneToAsk)
            throw new AppException(StatusCodes.Status409Conflict, "ALERT_AUTO", "แจ้งเตือนนี้หายเองเมื่อทำเรื่องนั้นเสร็จ");
        if (alert.ResolvedOn is not null)
            throw new AppException(StatusCodes.Status409Conflict, "ALERT_RESOLVED", "ปิดเรื่องนี้ไปแล้ว");

        (alert.ResolvedOn, alert.ResolvedById, alert.ResolutionNote) = (clock.Today, current.Id, text);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }
}
