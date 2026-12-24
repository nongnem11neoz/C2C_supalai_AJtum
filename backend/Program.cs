using System.Text.Json;
using System.Text.Json.Serialization;
using Backend.Common;
using Backend.Data;
using Backend.Data.Seed;
using Backend.Services.Alerts;
using Backend.Services.Auth;
using Backend.Services.Checklist;
using Backend.Services.DayOne;
using Backend.Services.Demo;
using Backend.Services.Missions;
using Backend.Services.NewHires;
using Backend.Services.People;
using Backend.Services.Progress;
using Backend.Services.Schedule;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ต้องตั้ง 2 ที่ ที่แรกใช้กับ Controller ที่สองใช้ตอนสร้างเอกสาร OpenAPI ถ้าขาดที่ใดที่หนึ่ง type ฝั่งเว็บจะผิด
static void ConfigureJson(JsonSerializerOptions options)
{
    options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower, allowIntegerValues: false));
    options.NumberHandling = JsonNumberHandling.Strict;
}
builder.Services.AddControllers().AddJsonOptions(o => ConfigureJson(o.JsonSerializerOptions));
builder.Services.ConfigureHttpJsonOptions(o => ConfigureJson(o.SerializerOptions));

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<AppExceptionHandler>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o =>
{
    o.Cookie.Name = "c2c_session";
    o.Cookie.HttpOnly = true;
    o.Cookie.SameSite = SameSiteMode.Lax;
    o.ExpireTimeSpan = TimeSpan.FromHours(8);
    o.SlidingExpiration = true;
});
builder.Services.AddAuthorization();

builder.Services.AddDbContext<AppDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    if (string.IsNullOrWhiteSpace(connectionString))
        throw new InvalidOperationException("Configure ConnectionStrings:DefaultConnection before using the database.");
    options.UseNpgsql(connectionString);
});

var frontendOrigin = builder.Configuration["Frontend:Origin"] ?? "http://localhost:3000";
builder.Services.AddCors(options => options.AddPolicy("Frontend", policy =>
    policy.WithOrigins(frontendOrigin).AllowAnyHeader().AllowAnyMethod()));

// ทุกฟีเจอร์ลงทะเบียน service ในไฟล์ <ชื่อ>Module.cs ของตัวเอง คนอื่นจะได้ไม่ต้องแก้ไฟล์นี้
builder.Services.AddCommon(builder.Configuration);
builder.Services.AddAuth();
builder.Services.AddDemo();
builder.Services.AddNewHires();
builder.Services.AddChecklist();
builder.Services.AddSchedule();
builder.Services.AddDayOne();
builder.Services.AddProgress();
builder.Services.AddAlerts();
builder.Services.AddPeople();
builder.Services.AddMissions();

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    // เครื่องที่เพิ่ง clone มาจะได้ไม่ต้องสั่งสร้างตารางและใส่ข้อมูลเอง
    await DemoSeeder.InitializeAsync(app.Services);
}
app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }));
app.MapControllers();
app.Run();

// ให้เทสต์เรียก WebApplicationFactory<Program> ได้
public partial class Program;
