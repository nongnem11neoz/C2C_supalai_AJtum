namespace Backend.Models;

/// <summary>สิ่งที่ส่งในภารกิจ เก็บเป็น JSON เพราะแต่ละภารกิจมีช่องไม่เหมือนกัน</summary>
public class MissionSubmission
{
    public Guid Id { get; set; }
    public Guid NewHireId { get; set; }
    public required string MissionCode { get; set; }
    public required string Payload { get; set; }
    public DateOnly SubmittedOn { get; set; }
}

public class Ticket
{
    public Guid Id { get; set; }
    public Guid NewHireId { get; set; }
    public required string MissionCode { get; set; }
    public DateOnly EarnedOn { get; set; }
    public DateOnly? SpentOn { get; set; }
}

public class Prize
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public int UnitCost { get; set; }
    public int Stock { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
}

public class Coupon
{
    public Guid Id { get; set; }
    public Guid NewHireId { get; set; }
    public Guid PrizeId { get; set; }
    /// <summary>คัดลอกชื่อไว้ HR เปลี่ยนชื่อของรางวัลทีหลังคูปองเดิมจะได้ไม่เปลี่ยน</summary>
    public required string PrizeName { get; set; }
    public required string Code { get; set; }
    public DateOnly IssuedOn { get; set; }
    /// <summary>วันที่ HR ให้ของแล้ว ว่างคือยังไม่ได้รับ กันรหัสเดิมแลกซ้ำ</summary>
    public DateOnly? RedeemedOn { get; set; }
}
