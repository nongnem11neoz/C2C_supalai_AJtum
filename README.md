# Frontend + Backend Starter

Frontend: Next.js 16, React 19, TypeScript, MUI 7  
Backend: ASP.NET Core .NET 10, EF Core 10, PostgreSQL

## 1. ดาวน์โหลดและติดตั้งโปรแกรม

| โปรแกรม | เวอร์ชัน / รายละเอียด | ดาวน์โหลด |
| --- | --- | --- |
| Node.js | 22.13 ขึ้นไป (แนะนำ Node.js 22 LTS) | [nodejs.org](https://nodejs.org/) |
| .NET SDK | .NET 10 SDK สำหรับ Windows (ไม่ใช่ Runtime อย่างเดียว) | [dotnet.microsoft.com](https://dotnet.microsoft.com/download/dotnet/10.0) |
| Git | สำหรับ Clone และทำงานร่วมกันผ่าน GitHub | [git-scm.com](https://git-scm.com/downloads) |
| Visual Studio Code | โปรแกรมเปิดและแก้ไขโค้ด (แนะนำ) | [code.visualstudio.com](https://code.visualstudio.com/) |

หากใช้ Windows สามารถติดตั้ง .NET 10 SDK ผ่าน PowerShell ได้ด้วย:

```powershell
winget install Microsoft.DotNet.SDK.10
```

หลังติดตั้งให้ปิด VS Code แล้วเปิดใหม่ ตรวจสอบเครื่องมือใน Terminal:

```powershell
node --version
npm.cmd --version
dotnet --list-sdks
git --version
```

ต้องมี Node.js 22.13+ และ .NET SDK 10.x. หาก `dotnet` ยังไม่รู้จักทั้งที่ติดตั้งแล้ว ให้ตรวจ PATH หรือเปิด Terminal ใหม่

## 2. เปิดโปรเจกต์

แตก ZIP หรือ Clone Repository ที่ทีมแชร์ให้ แล้วเปิดโฟลเดอร์โปรเจกต์ใน VS Code. ถ้าเป็นชุด ZIP รวม ให้เปิดโฟลเดอร์ที่มีทั้ง `frontend/` และ `backend/`:

```text
project/
├── frontend/    # มี package.json
└── backend/     # มี Backend.csproj
```

เปิด Terminal 2 อันเพื่อรัน Backend และ Frontend แยกกัน

## 3. ตั้งค่าและรัน Backend (Terminal 1)

จากโฟลเดอร์หลักของโปรเจกต์:

```powershell
cd backend
dotnet restore
dotnet run
```

`dotnet restore` จะติดตั้ง NuGet Packages ตาม `.csproj` ให้อัตโนมัติ ไม่ต้องลง EF Core หรือ Npgsql แยกเอง

ตรวจสอบ API: http://localhost:5001/api/health

```json
{"status":"ok"}
```

## 4. ตั้งค่าและรัน Frontend (Terminal 2)

เปิด Terminal ใหม่จากโฟลเดอร์หลักของโปรเจกต์:

```powershell
cd frontend
Copy-Item .env.example .env.local
npm.cmd install
npm.cmd run dev
```

`npm.cmd install` จะติดตั้ง Next.js, React, TypeScript, MUI และ Dependencies อื่นตาม `package.json`. ถ้ามี `package-lock.json` ที่ทีม Commit ไว้แล้ว สามารถใช้ `npm.cmd ci` แทนได้

`.env.local` มีค่า URL Backend ตัวอย่าง:

```dotenv
NEXT_PUBLIC_API_BASE_URL=http://localhost:5001
```

ค่าดังกล่าวเตรียมไว้สำหรับใช้เมื่อเพิ่ม API Client ภายหลัง หน้า Frontend เริ่มต้นยังไม่ได้เรียก API เอง

เปิดเว็บไซต์: http://localhost:3000

## 5. ตั้งค่า PostgreSQL (เมื่อเริ่มทำฟีเจอร์ที่ใช้ฐานข้อมูล)

**ยังไม่ต้องติดตั้ง PostgreSQL หากเพียงต้องการทดลองรัน Frontend และ Backend Health Endpoint**

หากเริ่มพัฒนาฟีเจอร์ที่ใช้ฐานข้อมูล ให้เลือกใช้ [PostgreSQL](https://www.postgresql.org/download/) ที่ติดตั้งเอง หรือ [Docker Desktop](https://www.docker.com/products/docker-desktop/) เพื่อใช้ `compose.yml` ที่เตรียมไว้

หากใช้ Docker ให้เปิด Docker Desktop แล้วรันจาก `backend/`:

```powershell
docker compose up -d postgres
docker compose ps
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=appdb;Username=app;Password=app_local_only"
```

ตั้งค่าตามฐานข้อมูลจริงหากไม่ได้ใช้ Docker. รหัสผ่านข้างต้นเป็นค่า Local Development เท่านั้น. ยังไม่ต้องสร้าง EF Core Migration จนกว่าทีมจะเพิ่ม Entity และ Database Schema จริง

## 6. URL และการหยุดโปรแกรม

| ส่วน | URL |
| --- | --- |
| Frontend | http://localhost:3000 |
| Backend API Health Check | http://localhost:5001/api/health |

เปิดทั้งสอง Terminal ค้างไว้ระหว่างทำงาน และกด `Ctrl + C` ใน Terminal ที่ต้องการหยุด Server. ครั้งต่อไปไม่ต้องติดตั้ง Dependencies ใหม่ทุกครั้ง สามารถใช้ `dotnet run` และ `npm.cmd run dev` ในโฟลเดอร์ของแต่ละส่วนได้เลย
