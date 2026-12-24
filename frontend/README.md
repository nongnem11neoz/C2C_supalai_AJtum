# frontend

เว็บของ C2C Onboarding (Next.js 16, React 19, TypeScript, MUI 7)

วิธีรันอยู่ใน [README หลัก](../README.md) ที่รากของ repo หน้าจอและข้อความทั้งหมดอยู่ใน [`SPEC.md`](../SPEC.md) ข้อ 10–11

- `src/app/` เส้นทางของแต่ละหน้า
- `src/features/` หน้าจอและการเรียก API แยกตามฟีเจอร์
- `src/components/` ส่วนที่ใช้ร่วมกัน (โครงหน้า แถบเดโม ป้ายสถานะ)
- `src/lib/` ตัวเรียก API, ชนิดข้อมูลที่สร้างจาก API (`npm.cmd run gen:api`) และวันที่ภาษาไทย
- `src/theme/` สีและธีม

เว็บเรียก API ผ่าน `/api` ของ Next ปลายทางตั้งด้วย `API_URL` (ดู `.env.example`) ห้ามใส่ secret ใน `NEXT_PUBLIC_*`
