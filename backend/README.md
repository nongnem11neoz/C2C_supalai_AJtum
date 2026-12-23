# backend

ASP.NET Core Web API (.NET 10), EF Core 10, Npgsql PostgreSQL provider. ยังไม่มี entity, migration, controller, repository หรือ business logic ของฟีเจอร์จริง

```powershell
dotnet restore
dotnet run
```

ตรวจ http://localhost:5001/api/health. Health endpoint ไม่แตะฐานข้อมูล. `Data/AppDbContext.cs` เป็น DbContext ว่างสำหรับเพิ่ม models ภายหลัง

## PostgreSQL (เมื่อต้องเริ่มทำฟีเจอร์ DB)

หากใช้ local Docker ให้รัน:

```powershell
docker compose up -d postgres
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=appdb;Username=app;Password=app_local_only"
```

หากมี DB อยู่แล้วให้ใช้ connection string ของทีมผ่าน user-secrets หรือ `ConnectionStrings__DefaultConnection` environment variable. รหัสผ่านใน Compose เป็น local development เท่านั้น

เมื่อทีมเพิ่ม entity และ DbSet แล้ว ค่อยสร้าง migration:

```powershell
dotnet tool restore
dotnet ef migrations add InitialCreate --output-dir Data/Migrations
dotnet ef database update
```

สร้างและ commit migration เพียงครั้งแรกเมื่อมีโมเดลจริง. ไม่ต้อง migrate ฐานข้อมูลว่างตอนเริ่ม

## โครงสร้าง

- `Controllers/` — endpoints ของฟีเจอร์
- `Services/` — business logic
- `Models/` — entities
- `DTOs/` — request/response models
- `Repositories/` — data access (หากทีมต้องการ)
- `Data/` — EF Core DbContext

ตั้ง `Frontend__Origin` เพื่อกำหนด CORS ให้ตรงกับ frontend จริง. `AllowedHosts` สำหรับ localhost development เท่านั้น ให้ปรับก่อน deploy. ยังไม่มี authentication หรือ authorization

ตรวจ compile: `dotnet build`.
