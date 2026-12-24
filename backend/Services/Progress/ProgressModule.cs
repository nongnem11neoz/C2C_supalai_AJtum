namespace Backend.Services.Progress;

/// <summary>ลงทะเบียน service ของฟีเจอร์ Progress เจ้าของฟีเจอร์เพิ่มของตัวเองที่นี่ ไม่ต้องแก้ Program.cs</summary>
public static class ProgressModule
{
    public static IServiceCollection AddProgress(this IServiceCollection services)
    {
        services.AddScoped<ProgressQueries>();
        services.AddScoped<GoalService>();
        services.AddScoped<CheckInService>();
        return services;
    }
}
