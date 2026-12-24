namespace Backend.Services.Schedule;

/// <summary>ลงทะเบียน service ของฟีเจอร์ Schedule เจ้าของฟีเจอร์เพิ่มของตัวเองที่นี่ ไม่ต้องแก้ Program.cs</summary>
public static class ScheduleModule
{
    public static IServiceCollection AddSchedule(this IServiceCollection services)
    {
        services.AddScoped<ScheduleService>();
        return services;
    }
}
