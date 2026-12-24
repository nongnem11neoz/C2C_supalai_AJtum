namespace Backend.Services.People;

/// <summary>ลงทะเบียน service ของฟีเจอร์ People เจ้าของฟีเจอร์เพิ่มของตัวเองที่นี่ ไม่ต้องแก้ Program.cs</summary>
public static class PeopleModule
{
    public static IServiceCollection AddPeople(this IServiceCollection services)
    {
        services.AddScoped<BuddyService>();
        services.AddScoped<PeopleService>();
        return services;
    }
}
