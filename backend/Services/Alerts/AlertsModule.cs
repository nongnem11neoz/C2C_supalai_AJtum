namespace Backend.Services.Alerts;

/// <summary>ลงทะเบียน service ของฟีเจอร์ Alerts เจ้าของฟีเจอร์เพิ่มของตัวเองที่นี่ ไม่ต้องแก้ Program.cs</summary>
public static class AlertsModule
{
    public static IServiceCollection AddAlerts(this IServiceCollection services)
    {
        // Phase 6 เปลี่ยนเป็นตัวจริง
        services.AddScoped<IAlertEvaluator, NoAlertEvaluator>();
        return services;
    }
}
