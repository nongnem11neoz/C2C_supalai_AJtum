# backend

API ของ C2C Onboarding (ASP.NET Core .NET 10, EF Core 10, PostgreSQL)

วิธีรัน ผู้ใช้ตัวอย่าง และค่าที่ต้องตั้ง อยู่ใน [README หลัก](../README.md) ที่รากของ repo ส่วนกฎและเส้นทาง API ทั้งหมดอยู่ใน [`SPEC.md`](../SPEC.md)

- `Controllers/` เส้นทาง API
- `Services/` โค้ดของแต่ละฟีเจอร์
- `Rules/` กฎที่ไม่แตะฐานข้อมูล (ซ้อมวันแรก วงล้อ ฯลฯ)
- `Models/` `DTOs/` ตารางและรูปแบบคำขอคำตอบ
- `Data/` DbContext, migration และข้อมูลตัวอย่าง

ตรวจว่าเปิดได้: http://localhost:5001/api/health
