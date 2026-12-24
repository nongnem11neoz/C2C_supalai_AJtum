namespace Backend.Services.Checklist;

/// <summary>ลงทะเบียน service ของฟีเจอร์ Checklist เจ้าของฟีเจอร์เพิ่มของตัวเองที่นี่ ไม่ต้องแก้ Program.cs</summary>
public static class ChecklistModule
{
    public static IServiceCollection AddChecklist(this IServiceCollection services)
    {
        services.AddScoped<IChecklistSync, ChecklistSync>();
        services.AddScoped<ChecklistService>();
        services.AddScoped<DocumentService>();
        return services;
    }
}
