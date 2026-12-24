# เรื่องที่ตกลงกันแล้ว

คำตอบจาก Phase 0 (24 ธ.ค. 2569) เรื่องที่ตอบแล้วไม่ต้องถามซ้ำ

| # | เรื่อง | ตกลงว่า |
|---|---|---|
| 1 | พอร์ตฐานข้อมูล | `backend/compose.yml` ใช้ `${DB_PORT:-5432}` เครื่องไหน 5432 ไม่ว่างให้ตั้ง `DB_PORT` ใน `backend/.env` (ไม่เข้า git) และตั้ง connection string ผ่าน user-secrets ให้พอร์ตตรงกัน เครื่องของภูใช้ 5433 ห้ามแตะ container `se_dev2_db` |
| 1.1 | ฐานข้อมูลของเทสต์ | เทสต์ API อ่าน connection string เดียวกับ API (รวม user-secrets) แล้วเปลี่ยนแค่ชื่อฐานข้อมูลเป็น `appdb_test` ห้ามเขียนพอร์ตตายตัวในเทสต์ |
| 2 | เพื่อนที่ทำโครง | รู้แล้ว ทำต่อบน branch ของตัวเอง |
| 3 | ใครทำอะไร | ภูเป็นคน A เครื่องนี้เริ่ม Phase 1 |
| 4 | เวอร์ชัน | ยืนยัน Next.js 16, .NET 10, PostgreSQL 17 |
| 5 | ข้อมูลจริงจาก HR | ยังไม่มี ใช้ข้อมูลสมมติในข้อ 12 |
| 6 | ชื่อและโลโก้ศุภาลัย | ไม่ใช้ ใช้ชื่อ "C2C Onboarding" |
| 7 | commit และ push | หลังผู้ใช้พิมพ์ OK ให้ AI commit บน branch ของคนนั้น ส่วน push ผู้ใช้ทำเอง |
| 8 | ไฟล์ SPEC และ docs | commit `SPEC.md`, `AGENTS.md`, `CLAUDE.md` และ `docs/` ไปพร้อม Phase 1 ส่วน `docs/starter/` ลบหลัง check ผ่าน |
| 9 | `npm run check` | เปิดฐานข้อมูลเอง (`npm run db`) เป็นขั้นแรก เพราะเทสต์ API ต้องใช้ PostgreSQL |
| 10 | กรรมการรันโค้ดเอง | README ต้องรันได้ใน 5 คำสั่ง ไม่ทำ Docker ของ API และเว็บ |
| 11 | ถ้าเวลาไม่พอ | ตัดตามข้อ 13.2 ได้ แต่ต้องถามก่อนตัดทุกครั้ง |
| 12 | บอกเรื่องใช้ AI | เขียนใน README ตรงๆ ว่า AI ช่วยส่วนไหน ทีมออกแบบและตรวจเองส่วนไหน |
| 13 | ย้ายไฟล์ CI | รอบนี้ยังไม่ย้าย **รอถามเพื่อน** ถ้าได้ให้รวมเป็น `.github/workflows/ci.yml` ที่ราก และเพิ่ม PostgreSQL ใน CI |

## จุดที่ SPEC ไม่ชัด ตกลงแล้ว

- Phase 0 ไม่มี `docs/phase-0.md` และไม่รัน `npm run check` เพราะห้ามสร้างไฟล์ คำตอบ Phase 0 จดในไฟล์นี้แทน
- `appsettings.Development.json` คงพอร์ต 5432 ไว้เป็นค่าเริ่มต้น เครื่องที่ใช้พอร์ตอื่นตั้งทับด้วย user-secrets
- `dotnet new xunit` ได้ xunit 2.9.3 ใช้ตามนั้น
- โฟลเดอร์ `.github/modernize/` ที่รากมาจาก extension ในเครื่อง ไม่ใช่ของโปรเจค ไม่แตะ

## ตกลงเพิ่มตอนจบ Phase 1

- อัปเดตแพ็กเกจ NuGet และ `dotnet-ef` ได้เฉพาะ patch ของ 10.0.x ห้ามขึ้น 11 (ตอนนี้ 10.0.16, Npgsql 10.0.4) และใส่ `Microsoft.EntityFrameworkCore.Relational` 10.0.16 ไม่มี PrivateAssets ให้เทสต์ได้เวอร์ชันเดียวกับ API
- ไฟล์ข้อความใช้ LF (`.gitattributes` ที่ราก)
- branch ของภูชื่อ `criminas/onboarding` ห้ามสร้างชื่อเก่า `phu/onboarding` ขึ้นมาใหม่
