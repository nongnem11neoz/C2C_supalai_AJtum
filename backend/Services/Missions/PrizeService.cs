using System.Security.Cryptography;
using Backend.Common;
using Backend.Data;
using Backend.DTOs.Missions;
using Backend.Models;
using Backend.Rules;
using Backend.Services.NewHires;
using Microsoft.EntityFrameworkCore;

namespace Backend.Services.Missions;

/// <summary>
/// วงล้อ คูปอง และของรางวัล (F7 ส่วนหลัง SPEC ข้อ 8.8) สุ่มที่นี่เท่านั้น ช่องและการเลือกของใช้ Rules/PrizeWheel
/// หัวหน้าไม่มีเส้นทางไหนเห็นตั๋ว คูปอง หรือของที่ได้ พนักงานใหม่เห็นแค่คูปองของตัวเอง
/// </summary>
public sealed class PrizeService(AppDbContext db, NewHireAccess access, IClock clock)
{
    public const string CodeAlphabet = "23456789ABCDEFGHJKMNPQRSTUVWXYZ";

    /// <summary>
    /// หมุนวงล้อ ขั้นตอนล็อก 4 ขั้นตามข้อ 8.8 ใน transaction เดียว
    /// 1 ล็อกแถว NewHire ของตัวเอง กดรัวจึงใช้ตั๋วทีละใบ 2 หาตั๋วที่ยังไม่ใช้ 3 ล็อกของที่ยังเหลือเรียงตาม Id
    /// ไม่เหลือเลย throw ก่อนแตะตั๋ว (transaction ยกเลิก ตั๋วไม่หาย) 4 สุ่ม ลดจำนวน ใช้ตั๋ว ออกคูปอง
    /// </summary>
    public async Task<SpinResponse> SpinAsync()
    {
        var mine = await access.MineAsync(q => q.AsNoTracking());
        await using var tx = await db.Database.BeginTransactionAsync();

        await db.NewHires.FromSql($"SELECT * FROM \"NewHires\" WHERE \"Id\" = {mine.Id} FOR UPDATE").AsNoTracking().ToListAsync();

        var ticket = await db.Tickets.Where(t => t.NewHireId == mine.Id && t.SpentOn == null)
            .OrderBy(t => t.EarnedOn).ThenBy(t => t.Id).FirstOrDefaultAsync()
            ?? throw new AppException(StatusCodes.Status409Conflict, "NO_TICKET", "ยังไม่มีตั๋ว ทำภารกิจก่อน");

        // Postgres ตรวจ WHERE ใหม่หลังรอล็อก ของที่อีกคนเพิ่งหยิบชิ้นสุดท้ายไปจึงไม่ติดมา
        var prizes = await db.Prizes
            .FromSql($"SELECT * FROM \"Prizes\" WHERE \"Stock\" > 0 AND \"IsActive\" ORDER BY \"Id\" FOR UPDATE").ToListAsync();
        if (prizes.Count == 0)
            throw new AppException(StatusCodes.Status409Conflict, "NO_PRIZE_LEFT", "ของรางวัลหมดแล้ว ตั๋วของคุณยังอยู่");

        var (wheel, segments) = Wheel(prizes);
        var won = PrizeWheel.Pick(wheel, n => RandomNumberGenerator.GetInt32(n));
        var segment = segments.Single(s => s.PrizeId == won.Id);
        var stopAngle = StopAngle(segment, RandomNumberGenerator.GetInt32(0, 10001) / 10000.0);

        var prize = prizes.Single(p => p.Id == won.Id);
        prize.Stock--;
        ticket.SpentOn = clock.Today;
        var code = await NewCodeAsync();
        db.Coupons.Add(new Coupon
        {
            Id = Guid.CreateVersion7(), NewHireId = mine.Id, PrizeId = prize.Id, PrizeName = prize.Name, Code = code, IssuedOn = clock.Today,
        });
        await db.SaveChangesAsync();
        await tx.CommitAsync();

        var left = await db.Tickets.CountAsync(t => t.NewHireId == mine.Id && t.SpentOn == null);
        return new SpinResponse(prize.Name, code, stopAngle, segments, left);
    }

    /// <summary>ช่องของวงล้อตอนนี้ ใช้ใน GET /me/missions</summary>
    public async Task<IReadOnlyList<WheelSegmentView>> SegmentsAsync() =>
        Wheel(await db.Prizes.AsNoTracking().Where(p => p.IsActive && p.Stock > 0).ToListAsync()).Segments;

    public async Task<IReadOnlyList<CouponView>> MyCouponsAsync(Guid newHireId) =>
        await db.Coupons.AsNoTracking().Where(c => c.NewHireId == newHireId)
            .OrderByDescending(c => c.IssuedOn).ThenByDescending(c => c.Id)
            .Select(c => new CouponView(c.PrizeName, c.Code, c.IssuedOn, c.RedeemedOn)).ToListAsync();

    /// <summary>มุมที่หยุด อยู่ระหว่าง 20–80% ของช่องที่ได้ ลูกศรจึงไม่ตกบนเส้นแบ่ง r คือเลขสุ่ม 0–1</summary>
    public static double StopAngle(WheelSegmentView s, double r) =>
        s.StartAngle + (s.EndAngle - s.StartAngle) * (0.2 + 0.6 * r);

    /// <summary>
    /// เรียงช่องตามลำดับในตารางข้อ 8.8 (SortOrder) ของใหม่ไปท้าย ใช้ลำดับเดียวกันทั้งตอนวาดและตอนเลือก
    /// ช่องกับเลขสุ่มจึงตรงกัน (Id เป็น UUIDv7 ที่สร้างในมิลลิวินาทีเดียวกันอาจไม่เรียงตามลำดับ จึงไม่ใช้ Id เรียงช่อง)
    /// </summary>
    private static (List<WheelPrize> Wheel, IReadOnlyList<WheelSegmentView> Segments) Wheel(IEnumerable<Prize> prizes)
    {
        var wheel = prizes.Where(p => p.IsActive && p.Stock > 0).OrderBy(p => p.SortOrder).ThenBy(p => p.Id)
            .Select(p => new WheelPrize(p.Id, p.Name, p.Stock)).ToList();
        var stock = wheel.ToDictionary(p => p.Id, p => p.Stock);
        var segments = PrizeWheel.Segments(wheel)
            .Select((s, i) => new WheelSegmentView(s.PrizeId, i + 1, s.Name, stock[s.PrizeId], s.StartAngle, s.EndAngle)).ToList();
        return (wheel, segments);
    }

    /// <summary>รหัส C2C- ตามด้วย 6 ตัวจากชุดที่ไม่มีตัวที่สับสนง่าย (0 O 1 I L) ชนกับของเดิมสุ่มใหม่ ไม่เกิน 5 ครั้ง</summary>
    private async Task<string> NewCodeAsync()
    {
        for (var i = 0; i < 5; i++)
        {
            var code = "C2C-" + RandomNumberGenerator.GetString(CodeAlphabet, 6);
            if (!await db.Coupons.AnyAsync(c => c.Code == code)) return code;
        }
        throw new InvalidOperationException("สุ่มรหัสคูปองไม่ซ้ำไม่ได้");
    }
}
