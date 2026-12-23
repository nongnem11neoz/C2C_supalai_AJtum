# frontend

Next.js 16 (App Router), React 19, TypeScript, MUI 7. ไม่มี feature ตัวอย่างหรือ logic เฉพาะระบบ

```powershell
npm.cmd install
npm.cmd run dev
```

http://localhost:3000 แสดงเฉพาะชื่อโปรเจกต์เพื่อยืนยันว่า frontend ทำงาน

- `src/app/` — routes, layout, page
- `src/components/` — MUI ThemeProvider และส่วน UI ร่วม
- `src/features/` — ว่างสำหรับ feature ใหม่
- `src/lib/` — ว่างสำหรับ utilities และ API client
- `public/` — static assets

เมื่อเริ่มเชื่อม Backend ให้ copy `.env.example` เป็น `.env.local` และตั้ง `NEXT_PUBLIC_API_BASE_URL`. ยังไม่มีการเรียก API ในหน้าเว็บ. ห้ามใส่ secret ใน `NEXT_PUBLIC_*`

```powershell
npm.cmd run typecheck
npm.cmd run build
```

Commit `package-lock.json` หลัง `npm install` สำเร็จ และเปลี่ยน CI เป็น `npm ci`. เอกสาร: https://nextjs.org/docs/app/getting-started/installation และ https://mui.com/material-ui/integrations/nextjs/
