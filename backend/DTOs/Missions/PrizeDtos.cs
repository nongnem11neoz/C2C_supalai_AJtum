namespace Backend.DTOs.Missions;

/// <summary>ช่องของวงล้อ No คือเลขที่เขียนในช่องและในรายการโอกาส (เริ่ม 1) มุม 0 อยู่ด้านบน นับตามเข็มนาฬิกา</summary>
public sealed record WheelSegmentView(Guid PrizeId, int No, string Name, int Stock, double StartAngle, double EndAngle);

/// <summary>คูปองของพนักงานใหม่ PrizeName เป็นชื่อตอนได้ HR แก้ชื่อของทีหลังก็ไม่เปลี่ยน RedeemedOn ว่างคือยังไม่ได้รับของ</summary>
public sealed record CouponView(string PrizeName, string Code, DateOnly IssuedOn, DateOnly? RedeemedOn);

/// <summary>ผลการหมุน Segments คือช่องก่อนหักของ หน้าเว็บวาดชุดนี้แล้วหมุนไปที่ StopAngle</summary>
public sealed record SpinResponse(
    string PrizeName, string CouponCode, double StopAngle, IReadOnlyList<WheelSegmentView> Segments, int TicketsLeft);

// ---------- HR ----------

public sealed record PrizeView(Guid Id, string Name, int UnitCost, int Stock, bool IsActive, int GivenCount);

/// <summary>ตัวเลขรับเป็น double เพื่อตอบ error ภาษาไทยเองเมื่อไม่ใช่จำนวนเต็ม ของใหม่เปิดใช้เสมอ</summary>
public sealed record PrizeCreateRequest(string? Name, double? UnitCost, double? Stock);

/// <summary>ExpectedStock คือจำนวนที่ HR เห็นตอนโหลด ถ้ามีคนหมุนได้ของนี้ไประหว่างนั้น ตอบ 409 PRIZE_STOCK_CHANGED</summary>
public sealed record PrizeUpdateRequest(string? Name, double? UnitCost, double? Stock, bool? IsActive, int? ExpectedStock);

public sealed record HrCouponView(
    Guid Id, Guid NewHireId, string NewHireName, string PrizeName, string Code, DateOnly IssuedOn, DateOnly? RedeemedOn);
