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

## เริ่มเร็ว (วิธีรันหลัก ตั้งแต่ Phase 1)

ต้องมี Node.js 22.13+, .NET SDK 10 และ Docker Desktop (เปิดไว้) แล้วรันที่รากของ repo:

```powershell
npm.cmd run setup   # ครั้งแรกหลัง clone: ลงแพ็กเกจของราก เว็บ และ API
npm.cmd run db      # เปิด PostgreSQL 17 ใน Docker
npm.cmd run dev     # เปิด API (5001) และเว็บ (3000) พร้อมกัน
```

เปิด http://localhost:3000 แล้วเลือกผู้ใช้ (ล็อกอินจำลอง) API จะสร้างตารางและใส่ข้อมูลตัวอย่างให้เองถ้าฐานข้อมูลยังว่าง

| คำสั่ง | ทำอะไร |
| --- | --- |
| `npm.cmd run check` | เปิดฐานข้อมูล, build API, รันเทสต์, typecheck และ build เว็บ ตามลำดับ หยุดทันทีเมื่อมีตัวไหนไม่ผ่าน |
| `npm.cmd run gen:api` | สร้าง `frontend/src/lib/api-types.ts` ใหม่จาก API ที่กำลังเปิดอยู่ |

เว็บเรียก API ผ่าน `/api` ของ Next (ตั้งปลายทางด้วย `API_URL` ดู `frontend/.env.example`) จึงไม่ต้องตั้ง `NEXT_PUBLIC_API_BASE_URL` แล้ว

### ถ้าพอร์ต 5432 ในเครื่องไม่ว่าง

เช่น มี PostgreSQL ของวิชาอื่นใช้อยู่ ห้ามปิดของเดิม ให้ใช้พอร์ตอื่น (ตัวอย่างใช้ 5433) ตั้ง 2 อย่าง

1. สร้างไฟล์ `backend/.env` (git ไม่เก็บไฟล์นี้) ใส่บรรทัด `DB_PORT=5433` แล้ว `npm.cmd run db` จะเปิดฐานข้อมูลที่พอร์ตนั้น
2. บอก API ให้ใช้พอร์ตเดียวกัน รันในโฟลเดอร์ `backend/`:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=127.0.0.1;Port=5433;Database=appdb;Username=app;Password=app_local_only"
```

เทสต์ใช้ค่านี้เหมือนกัน แค่เปลี่ยนชื่อฐานข้อมูลเป็น `appdb_test` เอง ไม่ต้องตั้งเพิ่ม

หัวข้อ 3–6 ด้านล่างเป็นวิธีรันแยกทีละส่วนแบบเดิม ยังใช้ได้

## สมมติฐานเรื่องข้อมูลจาก Manpower (ยังไม่ได้ยืนยันกับบริษัท)

คู่มือบริษัทหน้า 8 บอกว่า Manpower มีข้อมูลส่วนตัว ประเภทการจ้าง วันที่รับเข้าทำงาน และเลขคำขออัตรากำลัง และจะส่งต่อมาที่ Onboarding แต่ตอนนี้ยังไม่มีโค้ดส่งออก และรายการนั้นไม่ได้บอกตำแหน่ง ทีม หัวหน้า และวันเริ่มงาน เราจึงสมมติไว้ก่อนว่า

1. Manpower เรียก API ของเราเอง ที่ `POST /api/integrations/manpower/new-hires` พร้อม header `X-Api-Key` (ค่าอยู่ใน `Integrations:ManpowerApiKey` ค่าในไฟล์ตั้งค่าเป็นค่าสำหรับเครื่องพัฒนาเท่านั้น)
2. Manpower หาตำแหน่ง ทีม หัวหน้า และวันเริ่มงานได้จากเลขคำขออัตรากำลัง แล้วส่งมาด้วย
3. หัวหน้าส่งมาเป็น `managerId` คือรหัสผู้ใช้ในระบบเรา ถ้าหาไม่เจอหรือคนนั้นไม่ใช่หัวหน้า ระบบตอบ 400 และบอกว่าช่อง `managerId` ผิด ไม่สร้างหัวหน้าใหม่เองและไม่เดา **รูปแบบนี้ยังไม่ได้ยืนยันกับบริษัท**
4. ส่ง `externalId` เดิมซ้ำ ระบบตอบ 200 พร้อมรหัสเดิม ไม่เพิ่มแถว ช่องที่ระบบไม่ใช้ เช่น เลขบัตรประชาชน วันเกิด เพศ รูป จะถูกทิ้งตั้งแต่ตอนอ่านข้อมูล ไม่ถูกบันทึกและไม่เขียนลง log

โค้ดแปลงข้อมูลจาก Manpower อยู่ที่เดียวคือ `backend/Services/NewHires/ManpowerIntake.cs` (และรูปแบบข้อมูลใน `backend/DTOs/NewHires/NewHireDtos.cs` ชื่อ `ManpowerNewHireRequest`) รู้รูปแบบจริงเมื่อไรแก้ที่นี่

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

`.env.local` มีค่าปลายทางของ API ที่ Next ส่งต่อ `/api/*` ไปให้:

```dotenv
API_URL=http://localhost:5001
```

เปิดเว็บไซต์: http://localhost:3000

## 5. ตั้งค่า PostgreSQL (เมื่อเริ่มทำฟีเจอร์ที่ใช้ฐานข้อมูล)

ตั้งแต่ Phase 1 ระบบต้องใช้ฐานข้อมูลแล้ว วิธีที่ง่ายที่สุดคือ `npm.cmd run db` ที่รากของ repo (ดู "เริ่มเร็ว")

หากเริ่มพัฒนาฟีเจอร์ที่ใช้ฐานข้อมูล ให้เลือกใช้ [PostgreSQL](https://www.postgresql.org/download/) ที่ติดตั้งเอง หรือ [Docker Desktop](https://www.docker.com/products/docker-desktop/) เพื่อใช้ `compose.yml` ที่เตรียมไว้

หากใช้ Docker ให้เปิด Docker Desktop แล้วรันจาก `backend/`:

```powershell
docker compose up -d postgres
docker compose ps
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=appdb;Username=app;Password=app_local_only"
```

ตั้งค่าตามฐานข้อมูลจริงหากไม่ได้ใช้ Docker. รหัสผ่านข้างต้นเป็นค่า Local Development เท่านั้น. Migration อยู่ที่ `backend/Data/Migrations/` แล้ว โหมด Development จะสร้างตารางให้เองตอนเปิด API

## 6. URL และการหยุดโปรแกรม

| ส่วน | URL |
| --- | --- |
| Frontend | http://localhost:3000 |
| Backend API Health Check | http://localhost:5001/api/health |

เปิดทั้งสอง Terminal ค้างไว้ระหว่างทำงาน และกด `Ctrl + C` ใน Terminal ที่ต้องการหยุด Server. ครั้งต่อไปไม่ต้องติดตั้ง Dependencies ใหม่ทุกครั้ง สามารถใช้ `dotnet run` และ `npm.cmd run dev` ในโฟลเดอร์ของแต่ละส่วนได้เลย

## สิ่งที่ต้องทำก่อนใช้จริง

- ตั้งงานให้เรียกตัวคิดแจ้งเตือน (`IAlertEvaluator.EvaluateAsync`) ของพนักงานใหม่ทุกคนทุกเช้า ตอนนี้แจ้งเตือนคิดใหม่เฉพาะตอนมีเหตุการณ์ในระบบ (รับพนักงานใหม่ เลือก Buddy ให้ฟีดแบ็ก เลื่อนวันเริ่มงาน) และตอนเลื่อนวันหรือเริ่มเดโมใหม่ ถ้าไม่มีใครกดอะไรเลย แจ้งเตือนที่ควรขึ้นตามวันจะยังไม่ขึ้น
