namespace Backend.Services.Missions;

/// <summary>ลงทะเบียน service ของฟีเจอร์ Missions เจ้าของฟีเจอร์เพิ่มของตัวเองที่นี่ ไม่ต้องแก้ Program.cs</summary>
public static class MissionsModule
{
    public static IServiceCollection AddMissions(this IServiceCollection services)
    {
        services.AddScoped<MissionService>();
        services.AddScoped<PrizeService>();
        services.AddScoped<PrizeAdminService>();
        return services;
    }
}
