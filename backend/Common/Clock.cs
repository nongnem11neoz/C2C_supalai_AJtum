using System.Globalization;
using Backend.Data;
using Backend.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend.Common;

/// <summary>"วันนี้" ของระบบ ทุกกฎต้องใช้ตัวนี้ ห้ามใช้ DateTime.Now เพราะโหมดเดโมเลื่อนวันได้</summary>
public interface IClock
{
    DateOnly Today { get; }
}

/// <summary>ของจริง ใช้วันที่ตามเวลาไทย ไม่ว่าเครื่องที่รันจะตั้งเขตเวลาไหน</summary>
public sealed class BangkokClock(TimeProvider time) : IClock
{
    private static readonly TimeZoneInfo Bangkok = TimeZoneInfo.FindSystemTimeZoneById("Asia/Bangkok");

    public DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(time.GetUtcNow(), Bangkok).DateTime);
}

/// <summary>
/// โหมดเดโม อ่านวันที่จาก AppSetting ชื่อ demo_today ในฐานข้อมูล
/// อ่านครั้งเดียวต่อ 1 request จะได้ใช้วันเดียวกันทั้ง request
/// </summary>
public sealed class DemoClock(AppDbContext db) : IClock
{
    public const string SettingKey = "demo_today";
    public static readonly DateOnly InitialToday = new(2027, 1, 13);

    private DateOnly? _today;

    public DateOnly Today => _today ??= Read();

    private DateOnly Read()
    {
        var value = db.AppSettings.AsNoTracking().Where(s => s.Key == SettingKey).Select(s => s.Value).FirstOrDefault();
        return value is null ? InitialToday : IsoDate.Parse(value);
    }

    /// <summary>เรียกหลังเปลี่ยนวันในฐานข้อมูล ให้ request นี้เห็นวันใหม่</summary>
    public void Forget() => _today = null;
}

/// <summary>วันที่แบบ "2027-01-18" ต้องระบุ InvariantCulture เพราะ Windows ภาษาไทยจะอ่านปีเป็น พ.ศ.</summary>
public static class IsoDate
{
    public static DateOnly Parse(string s) => DateOnly.ParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture);
    public static string Format(DateOnly d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}

public static class AppSettingExtensions
{
    public static async Task SetSettingAsync(this AppDbContext db, string key, string value)
    {
        var row = await db.AppSettings.FindAsync(key);
        if (row is null) db.AppSettings.Add(new AppSetting { Key = key, Value = value });
        else row.Value = value;
    }
}
