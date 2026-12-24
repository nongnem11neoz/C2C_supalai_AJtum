using System.Security.Cryptography;
using System.Text;
using Backend.Common;
using Backend.Data;
using Backend.DTOs.NewHires;
using Backend.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend.Services.NewHires;

/// <summary>
/// จุดรับคนที่ Manpower ส่งมา โค้ดแปลงข้อมูลจาก Manpower อยู่ในไฟล์นี้ที่เดียว รู้รูปแบบจริงเมื่อไรแก้ที่นี่
/// สมมติฐาน (ยังไม่ได้ยืนยันกับบริษัท): Manpower เรียก API นี้เอง และส่ง managerId เป็นรหัสผู้ใช้ในระบบเรา
/// ห้ามเขียนข้อมูลที่ส่งมาลง log เพราะเป็นข้อมูลส่วนบุคคล
/// </summary>
public sealed class ManpowerIntake(AppDbContext db, IClock clock, IConfiguration config)
{
    public bool IsValidKey(string? key)
    {
        var expected = config["Integrations:ManpowerApiKey"];
        if (string.IsNullOrEmpty(expected) || string.IsNullOrEmpty(key)) return false;
        // เทียบแบบใช้เวลาเท่ากันเสมอ จะได้เดา key จากเวลาที่ตอบไม่ได้
        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(key), Encoding.UTF8.GetBytes(expected));
    }

    /// <summary>ได้คนใหม่คืน (รหัส, true) ส่ง ExternalId ซ้ำคืน (รหัสเดิม, false) และไม่เพิ่มแถว</summary>
    public async Task<(Guid Id, bool Created)> ReceiveAsync(ManpowerNewHireRequest request)
    {
        // ตัดช่องว่างครั้งเดียวตรงนี้ แล้วใช้ค่านี้ทุกจุด ทั้งตอนเช็กว่าเคยส่ง ตอนบันทึก และตอนชนกัน
        var externalId = request.ExternalId.Trim();
        var existing = await ExistingIdAsync(externalId);
        if (existing is { } id) return (id, false);

        // ห้ามสร้างหัวหน้าใหม่เองหรือเดา หาไม่เจอให้บอกว่าช่องไหนผิด
        var managerExists = await db.Users.AnyAsync(u => u.Id == request.ManagerId && u.Role == UserRole.Manager);
        if (!managerExists) throw AppException.Field("managerId", "ไม่พบหัวหน้ารหัสนี้ในระบบ");
        var trackExists = await db.ChecklistTemplates.AnyAsync(t => t.Track == request.Track);
        if (!trackExists) throw AppException.Field("track", "ไม่รู้จักสายงานนี้");

        var item = ToInboxItem(request, externalId, clock.Today);
        db.ManpowerInboxItems.Add(item);
        try
        {
            await db.SaveChangesAsync();
            return (item.Id, true);
        }
        catch (DbUpdateException e) when (AppErrors.IsUniqueViolation(e))
        {
            // ส่งซ้ำพร้อมกัน 2 ครั้ง ครั้งที่สองชน unique index ให้ตอบเหมือนส่งซ้ำ
            db.ChangeTracker.Clear();
            return ((await ExistingIdAsync(externalId))!.Value, false);
        }
    }

    private Task<Guid?> ExistingIdAsync(string externalId) =>
        db.ManpowerInboxItems.Where(i => i.ExternalId == externalId).Select(i => (Guid?)i.Id).FirstOrDefaultAsync();

    /// <summary>แปลงข้อมูลของ Manpower เป็นแถวใน inbox เก็บเฉพาะช่องที่ระบบเราใช้</summary>
    private static ManpowerInboxItem ToInboxItem(ManpowerNewHireRequest r, string externalId, DateOnly today) => new()
    {
        Id = Guid.CreateVersion7(),
        ExternalId = externalId,
        RequestNo = r.RequestNo.Trim(),
        Title = r.Title.Trim(),
        FirstNameTh = r.FirstNameTh.Trim(),
        LastNameTh = r.LastNameTh.Trim(),
        FirstNameEn = r.FirstNameEn.Trim(),
        LastNameEn = r.LastNameEn.Trim(),
        Email = r.Email.Trim(),
        Phone = r.Phone.Trim(),
        EmploymentType = r.EmploymentType.Trim(),
        HiredOn = r.HiredOn!.Value,
        Position = r.Position.Trim(),
        TeamCode = r.TeamCode.Trim(),
        Track = r.Track.Trim(),
        ManagerId = r.ManagerId!.Value,
        StartDate = r.StartDate!.Value,
        ReceivedOn = today,
    };
}
