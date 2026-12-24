namespace Backend.Services.Auth;

/// <summary>ลงทะเบียน service ของฟีเจอร์ Auth ตอนต่อ SSO ให้เปลี่ยนในโฟลเดอร์นี้ที่เดียว</summary>
public static class AuthModule
{
    public static IServiceCollection AddAuth(this IServiceCollection services)
    {
        services.AddScoped<AuthService>();
        return services;
    }
}
