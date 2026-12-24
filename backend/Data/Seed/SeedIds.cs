namespace Backend.Data.Seed;

/// <summary>
/// รหัสผู้ใช้ในข้อมูลตัวอย่างเป็นค่าตายตัว กด "เริ่มเดโมใหม่" แล้ว cookie เดิมยังชี้ผู้ใช้คนเดิม จึงไม่หลุดจากระบบ
/// ตารางอื่นใช้ Guid.CreateVersion7() ตามปกติ
/// </summary>
public static class SeedIds
{
    public static readonly Guid Prae = U(1);
    public static readonly Guid Ake = U(2);
    public static readonly Guid Pui = U(3);
    public static readonly Guid Kong = U(4);
    public static readonly Guid Nok = U(5);
    public static readonly Guid Fon = U(6);
    public static readonly Guid Mint = U(7);
    public static readonly Guid Boss = U(8);
    public static readonly Guid June = U(9);
    public static readonly Guid PalmUser = U(10);
    public static readonly Guid NatUser = U(11);

    private static Guid U(int n) => new($"00000000-0000-0000-0000-{n:D12}");
}
