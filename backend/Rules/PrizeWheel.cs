namespace Backend.Rules;

public sealed record WheelPrize(Guid Id, string Name, int Stock);
public sealed record WheelSegment(Guid PrizeId, string Name, double StartAngle, double EndAngle);

/// <summary>วงล้อที่ช่องกว้างตามจำนวนของที่เหลือ โอกาสที่เห็นจึงเท่ากับโอกาสจริง</summary>
public static class PrizeWheel
{
    public static IReadOnlyList<WheelSegment> Segments(IEnumerable<WheelPrize> prizes)
    {
        var inStock = prizes.Where(p => p.Stock > 0).ToList();
        double total = inStock.Sum(p => p.Stock), angle = 0;
        var segments = new List<WheelSegment>();
        foreach (var p in inStock)
        {
            var end = angle + p.Stock / total * 360;
            segments.Add(new WheelSegment(p.Id, p.Name, angle, end));
            angle = end;
        }
        return segments;
    }

    /// <param name="nextInt">รับ n คืนเลขสุ่ม 0 ถึง n-1 ของจริงใช้ RandomNumberGenerator.GetInt32 ตอนเทสต์ส่งเลขตายตัว</param>
    public static WheelPrize Pick(IEnumerable<WheelPrize> prizes, Func<int, int> nextInt)
    {
        var inStock = prizes.Where(p => p.Stock > 0).ToList();
        if (inStock.Count == 0) throw new InvalidOperationException("ไม่มีของรางวัลเหลือ");
        var r = nextInt(inStock.Sum(p => p.Stock));
        foreach (var p in inStock)
        {
            if (r < p.Stock) return p;
            r -= p.Stock;
        }
        return inStock[^1];
    }
}
