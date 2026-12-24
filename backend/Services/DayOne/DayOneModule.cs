namespace Backend.Services.DayOne;

/// <summary>ลงทะเบียน service ของฟีเจอร์ DayOne เจ้าของฟีเจอร์เพิ่มของตัวเองที่นี่ ไม่ต้องแก้ Program.cs</summary>
public static class DayOneModule
{
    public static IServiceCollection AddDayOne(this IServiceCollection services)
    {
        // Phase 3 เปลี่ยนเป็นตัวจริง
        services.AddScoped<IDayOneSummary, NoDayOneSummary>();
        return services;
    }
}
