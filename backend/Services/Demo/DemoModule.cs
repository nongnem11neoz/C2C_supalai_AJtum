namespace Backend.Services.Demo;

/// <summary>ลงทะเบียน service ของเครื่องมือเดโม</summary>
public static class DemoModule
{
    public static IServiceCollection AddDemo(this IServiceCollection services)
    {
        services.AddScoped<DemoService>();
        return services;
    }
}
