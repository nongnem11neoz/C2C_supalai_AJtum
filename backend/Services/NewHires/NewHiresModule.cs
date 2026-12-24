namespace Backend.Services.NewHires;

/// <summary>ลงทะเบียน service ของฟีเจอร์ NewHires เจ้าของฟีเจอร์เพิ่มของตัวเองที่นี่ ไม่ต้องแก้ Program.cs</summary>
public static class NewHiresModule
{
    public static IServiceCollection AddNewHires(this IServiceCollection services)
    {
        services.AddSingleton<NewHireFactory>();
        services.AddScoped<NewHireAccess>();
        services.AddScoped<InboxService>();
        services.AddScoped<ManpowerIntake>();
        services.AddScoped<NewHireQueries>();
        services.AddScoped<StartDateService>();
        return services;
    }
}
