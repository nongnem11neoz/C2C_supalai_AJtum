using Backend.Rules;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace Backend.Common;

public static class CommonModule
{
    public static IServiceCollection AddCommon(this IServiceCollection services, IConfiguration config)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<CurrentUser>();
        services.AddSingleton(TimeProvider.System);

        // 400 ที่ .NET ตอบเองตอนข้อมูลไม่ผ่าน [Required] หรืออ่าน JSON ไม่ได้ ให้ title เป็นภาษาไทยเหมือน error อื่นของระบบ
        // ยังคง status 400 และ errors รายช่องไว้เหมือนเดิม
        services.Configure<ApiBehaviorOptions>(o => o.InvalidModelStateResponseFactory = context =>
        {
            var factory = context.HttpContext.RequestServices.GetRequiredService<ProblemDetailsFactory>();
            var problem = factory.CreateValidationProblemDetails(
                context.HttpContext, context.ModelState, StatusCodes.Status400BadRequest, "ข้อมูลไม่ถูกต้อง");
            problem.Extensions["code"] = "VALIDATION";
            return new BadRequestObjectResult(problem) { ContentTypes = { "application/problem+json" } };
        });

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
