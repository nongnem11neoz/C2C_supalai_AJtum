using Backend.Common;
using Backend.Data;
using Backend.DTOs.Missions;
using Backend.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend.Services.Missions;

/// <summary>หน้า /hr/prizes ของ HR: ของรางวัล (เพิ่ม แก้ ปิดใช้ ไม่มีลบ) และคูปองที่ออกไปแล้ว (กดว่าให้ของแล้ว)</summary>
public sealed class PrizeAdminService(AppDbContext db, IClock clock)
{
    public const int NameMin = 2, NameMax = 50, CostMax = 100_000, StockMax = 1_000;

    public async Task<IReadOnlyList<PrizeView>> ListAsync()
    {
        var given = await db.Coupons.GroupBy(c => c.PrizeId).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.Count);
        var prizes = await db.Prizes.AsNoTracking().OrderBy(p => p.SortOrder).ThenBy(p => p.Id).ToListAsync();
        return prizes.Select(p => View(p, given.GetValueOrDefault(p.Id))).ToList();
    }

    public async Task<PrizeView> CreateAsync(PrizeCreateRequest r)
    {
        var errors = new Dictionary<string, string[]>();
        var (name, cost, stock) = (Name(r.Name, errors), Number(r.UnitCost, "unitCost", CostMax, "ราคา", "บาท", errors),
            Number(r.Stock, "stock", StockMax, "จำนวน", "ชิ้น", errors));
        ThrowIfAny(errors);

        var order = (await db.Prizes.MaxAsync(p => (int?)p.SortOrder) ?? 0) + 1;
        var prize = new Prize { Id = Guid.CreateVersion7(), Name = name!, UnitCost = cost!.Value, Stock = stock!.Value, SortOrder = order, IsActive = true };
        db.Prizes.Add(prize);
        await db.SaveChangesAsync();
        return View(prize, 0);
    }

    /// <summary>
    /// แก้ของรางวัล ล็อกแถวก่อนตรวจ ExpectedStock ถ้าจำนวนตอนนี้ไม่ตรงกับที่ HR เห็นตอนโหลด (มีคนหมุนได้ไประหว่างนั้น)
    /// ตอบ 409 ไม่เขียนทับ จำนวนจึงไม่กลับไปเป็นค่าเก่า
    /// </summary>
    public async Task<PrizeView> UpdateAsync(Guid id, PrizeUpdateRequest r)
    {
        var errors = new Dictionary<string, string[]>();
        var (name, cost, stock) = (Name(r.Name, errors), Number(r.UnitCost, "unitCost", CostMax, "ราคา", "บาท", errors),
            Number(r.Stock, "stock", StockMax, "จำนวน", "ชิ้น", errors));
        if (r.IsActive is null) errors["isActive"] = ["เลือกว่าเปิดใช้หรือปิดใช้"];
        if (r.ExpectedStock is null) errors["expectedStock"] = ["ไม่มีจำนวนที่เห็นตอนโหลด โหลดหน้าใหม่แล้วลองอีกครั้ง"];
        ThrowIfAny(errors);

        await using var tx = await db.Database.BeginTransactionAsync();
        var prize = (await db.Prizes.FromSql($"SELECT * FROM \"Prizes\" WHERE \"Id\" = {id} FOR UPDATE").ToListAsync())
            .SingleOrDefault() ?? throw AppErrors.NotFound();
        if (prize.Stock != r.ExpectedStock)
            throw new AppException(StatusCodes.Status409Conflict, "PRIZE_STOCK_CHANGED", "จำนวนของเปลี่ยนไประหว่างที่แก้ ดูจำนวนล่าสุดแล้วบันทึกอีกครั้ง");
        (prize.Name, prize.UnitCost, prize.Stock, prize.IsActive) = (name!, cost!.Value, stock!.Value, r.IsActive!.Value);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return View(prize, await db.Coupons.CountAsync(c => c.PrizeId == id));
    }

    /// <summary>คูปองทั้งหมด ยังไม่ให้ของอยู่บนสุด แล้วเรียงจากใหม่ไปเก่า</summary>
    public async Task<IReadOnlyList<HrCouponView>> CouponsAsync()
    {
        var rows = await (from c in db.Coupons.AsNoTracking()
                          join n in db.NewHires.AsNoTracking() on c.NewHireId equals n.Id
                          select new { c, n.FirstName, n.Nickname }).ToListAsync();
        return rows.OrderBy(x => x.c.RedeemedOn != null).ThenByDescending(x => x.c.IssuedOn).ThenByDescending(x => x.c.Id)
            .Select(x => Coupon(x.c, x.Nickname ?? x.FirstName)).ToList();
    }

    /// <summary>บันทึกว่าให้ของแล้ว ย้อนไม่ได้ ล็อกแถวก่อนตรวจ กดซ้ำหรือกดพร้อมกันครั้งที่สองได้ 409 COUPON_REDEEMED</summary>
    public async Task<HrCouponView> RedeemAsync(Guid id)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var coupon = (await db.Coupons.FromSql($"SELECT * FROM \"Coupons\" WHERE \"Id\" = {id} FOR UPDATE").ToListAsync())
            .SingleOrDefault() ?? throw AppErrors.NotFound();
        if (coupon.RedeemedOn is not null) throw new AppException(StatusCodes.Status409Conflict, "COUPON_REDEEMED", "ให้ของไปแล้ว");
        coupon.RedeemedOn = clock.Today;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        var n = await db.NewHires.AsNoTracking().SingleAsync(x => x.Id == coupon.NewHireId);
        return Coupon(coupon, n.DisplayName);
    }

    private static PrizeView View(Prize p, int given) => new(p.Id, p.Name, p.UnitCost, p.Stock, p.IsActive, given);

    private static HrCouponView Coupon(Coupon c, string name) =>
        new(c.Id, c.NewHireId, name, c.PrizeName, c.Code, c.IssuedOn, c.RedeemedOn);

    private static string? Name(string? raw, Dictionary<string, string[]> errors)
    {
        var name = raw?.Trim() ?? "";
        if (name.Length is < NameMin or > NameMax) errors["name"] = [$"ชื่อของรางวัล {NameMin}–{NameMax} ตัวอักษร"];
        return name;
    }

    private static int? Number(double? raw, string field, int max, string label, string unit, Dictionary<string, string[]> errors)
    {
        if (raw is null) { errors[field] = [$"กรอก{label}"]; return null; }
        if (raw < 0 || raw > max || raw != Math.Floor(raw.Value))
        {
            errors[field] = [$"{label}เป็นจำนวนเต็ม 0–{max:N0} {unit}"];
            return null;
        }
        return (int)raw.Value;
    }

    private static void ThrowIfAny(Dictionary<string, string[]> errors)
    {
        if (errors.Count > 0) throw new AppException(StatusCodes.Status400BadRequest, "VALIDATION", "ข้อมูลไม่ถูกต้อง") { Errors = errors };
    }
}
