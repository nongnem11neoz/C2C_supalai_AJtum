using System.Net.Http.Json;
using Backend.Data;
using Backend.Data.Seed;
using Backend.Services.NewHires;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;

// เทสต์ API ใช้ฐานข้อมูลก้อนเดียวกัน ถ้ารันพร้อมกันจะล้างข้อมูลของกันและกัน
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace Backend.Tests;

/// <summary>
/// เปิด API จริงในหน่วยความจำ ต่อ PostgreSQL ตัวเดียวกับที่ API ใช้ (อ่านจาก user-secrets หรือ appsettings)
/// เปลี่ยนแค่ชื่อฐานข้อมูลเป็น appdb_test พอร์ตจึงตรงกับเครื่องนั้นเสมอ ไม่ต้องเขียนพอร์ตตายตัว
/// ไม่ใช้ฐานข้อมูลจำลองในหน่วยความจำ เพราะระบบพึ่งการล็อกแถวและ unique index ของ PostgreSQL
/// </summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    public const string TestDatabase = "appdb_test";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.AddDbContext<AppDbContext>((sp, options) =>
            {
                var config = sp.GetRequiredService<IConfiguration>();
                var cs = new NpgsqlConnectionStringBuilder(config.GetConnectionString("DefaultConnection")) { Database = TestDatabase };
                options.UseNpgsql(cs.ConnectionString);
            });
        });
    }

    /// <summary>กลับไปข้อมูลตั้งต้นในข้อ 12 เรียกก่อนแต่ละเทสต์</summary>
    public async Task ResetDatabaseAsync()
    {
        await using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        // กันพลาดไปล้างฐานข้อมูลที่ใช้พัฒนา
        if (db.Database.GetDbConnection().Database != TestDatabase)
            throw new InvalidOperationException("เทสต์ต้องใช้ฐานข้อมูล appdb_test เท่านั้น");
        await DemoSeeder.ResetAsync(db, scope.ServiceProvider.GetRequiredService<NewHireFactory>());
    }

    /// <summary>ได้ HttpClient ที่ล็อกอินเป็นผู้ใช้คนนั้นแล้ว (เก็บ cookie ให้เอง)</summary>
    public async Task<HttpClient> LoginAsync(Guid userId)
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/mock-login", new { userId });
        response.EnsureSuccessStatusCode();
        return client;
    }
}

/// <summary>ทุกคลาสเทสต์ API สืบจากตัวนี้ จะได้เริ่มจากข้อมูลตั้งต้นทุกเทสต์</summary>
public abstract class ApiTestBase(ApiFactory factory) : IClassFixture<ApiFactory>, IAsyncLifetime
{
    protected ApiFactory Factory => factory;

    public Task InitializeAsync() => factory.ResetDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;
}
