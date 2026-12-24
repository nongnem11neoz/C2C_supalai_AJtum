using Backend.Rules;

namespace Backend.Common;

public static class CommonModule
{
    public static IServiceCollection AddCommon(this IServiceCollection services, IConfiguration config)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<CurrentUser>();
        services.AddSingleton(TimeProvider.System);

        // เปิดโหมดเดโมแล้ววันนี้มาจากฐานข้อมูล ปิดแล้วใช้วันจริงตามเวลาไทย
        // DemoClock ลงทะเบียนไว้เสมอ เพราะ DemoController ต้องสร้างได้ก่อนจะตอบ 404 ตอนปิดโหมดเดโม
        services.AddScoped<DemoClock>();
        if (config.GetValue<bool>("Demo:Enabled"))
            services.AddScoped<IClock>(sp => sp.GetRequiredService<DemoClock>());
        else
            services.AddSingleton<IClock, BangkokClock>();

        var holidays = config.GetSection("Workdays:Holidays").Get<string[]>() ?? [];
        services.AddSingleton(new WorkdayCalendar(holidays.Select(IsoDate.Parse).ToHashSet()));
        services.AddSingleton(sp => new ProbationPlanner(sp.GetRequiredService<WorkdayCalendar>()));
        return services;
    }
}
