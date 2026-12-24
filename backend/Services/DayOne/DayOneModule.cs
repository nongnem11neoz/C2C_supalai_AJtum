namespace Backend.Services.DayOne;

/// <summary>ลงทะเบียน service ของฟีเจอร์ DayOne เจ้าของฟีเจอร์เพิ่มของตัวเองที่นี่ ไม่ต้องแก้ Program.cs</summary>
public static class DayOneModule
{
    public static IServiceCollection AddDayOne(this IServiceCollection services)
    {
        services.AddScoped<DayOneService>();
        services.AddScoped<DayOneActions>();
        services.AddScoped<IDayOneSummary, DayOneSummary>();
        return services;
    }
}
