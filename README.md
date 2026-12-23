# Team Web Base

ฐานโค้ด Full-stack แยก `backend/` กับ `frontend/` ที่ระดับเดียวกัน เหมาะสำหรับให้เพื่อนในทีมแบ่งฟีเจอร์ไปพัฒนาต่อ โดยมี Tasks เป็นตัวอย่างการเชื่อมหน้าเว็บ → REST API → Repository

## Tech stack

| ส่วน | เทคโนโลยี |
| --- | --- |
| Frontend | React, Vite, TypeScript, Tailwind CSS, React Router |
| Backend | Node.js, Express, TypeScript, Zod |
| Database | PostgreSQL + pg (ไม่ใช้ Prisma Engine) |
| Tests | Vitest, Supertest |
| Workflow | npm workspaces, GitHub Actions |

## โครงสร้าง

```text
team-web-base/
├── backend/
│   ├── db/                  # SQL initialization
│   ├── src/
│   │   ├── config/           # Environment validation
│   │   ├── db/               # Database initialization command
│   │   ├── features/tasks/   # Routes, service, repository, schemas
│   │   ├── lib/              # Error handling
│   │   ├── app.ts            # Express app (testable)
│   │   └── server.ts         # Entrypoint
│   ├── tests/
│   ├── .env.example
│   └── package.json
├── frontend/
│   ├── src/
│   │   ├── components/       # UI ที่ใช้ซ้ำได้
│   │   ├── features/tasks/   # Feature page, API client, schemas
│   │   ├── lib/              # HTTP client
│   │   ├── app.tsx           # Router
│   │   └── main.tsx          # Entrypoint
│   ├── .env.example
│   └── package.json
├── docs/
├── .github/workflows/
├── .gitignore
├── compose.yml
└── package.json              # คำสั่งรันสองส่วนพร้อมกัน
```

## เริ่มใช้งานบน Windows

ติดตั้ง Node.js 22.13+ (แนะนำ Node.js 22 LTS) และ Git ก่อน แตก ZIP แล้วเปิดโฟลเดอร์ที่มี `backend/`, `frontend/` และ `package.json` ใน VS Code จากนั้นเปิด PowerShell/Terminal ที่โฟลเดอร์นั้น:

```powershell
Copy-Item backend/.env.example backend/.env
npm.cmd install
npm.cmd run dev
```

เปิด **http://localhost:5173** และตรวจ API ที่ **http://127.0.0.1:4000/api/health**

โดยค่าเริ่มต้น `DATABASE_MODE=memory` ไม่ต้องตั้ง PostgreSQL และไม่ต้องดาวน์โหลด Prisma Engine ข้อมูล Tasks จะหายเมื่อ restart backend. ต้องมีอินเทอร์เน็ตสำหรับ `npm install` ครั้งแรก (หาก dependencies ยังไม่อยู่ใน cache)

บน macOS/Linux ใช้ `cp backend/.env.example backend/.env` และแทน `npm.cmd` ด้วย `npm` ได้

### รันแยกกันสอง Terminal (หลัง npm install ที่ root)

Terminal 1:

```powershell
cd backend
npm.cmd run dev
```

Terminal 2:

```powershell
cd frontend
npm.cmd run dev
```

หรือใช้ `npm.cmd run dev:backend` และ `npm.cmd run dev:frontend` จาก project root

## เปิด PostgreSQL จริง (Optional)

1. ตั้ง `DATABASE_MODE=postgres` และ `DATABASE_URL` ที่ `backend/.env`
2. หากมี Docker ให้เปิด PostgreSQL ด้วยคำสั่งที่ project root:

```powershell
docker compose up -d postgres
npm.cmd run db:init
npm.cmd run dev
```

หากมี PostgreSQL อยู่แล้วสามารถใช้ของเดิมได้โดยสร้างฐานข้อมูลและปรับ `DATABASE_URL` ให้ตรงกันก่อนรัน `db:init`

`db:init` ใช้ SQL แบบ idempotent สำหรับสร้างตารางตัวอย่างครั้งแรก ไม่ใช่ระบบจัดการ migration เต็มรูปแบบ สำหรับ schema ที่มีการเปลี่ยนแปลงภายหลังควรใช้ migration ที่มี version และ review ร่วมกันก่อน apply. อย่านำรหัสผ่านใน compose มาใช้กับระบบจริง

## คำสั่งที่ใช้บ่อย

| คำสั่งจาก root | หน้าที่ |
| --- | --- |
| `npm.cmd install` | ติดตั้ง dependencies ทั้ง backend และ frontend |
| `npm.cmd run dev` | รันทั้งสองส่วนพร้อมกัน |
| `npm.cmd run dev:backend` | รัน API อย่างเดียว |
| `npm.cmd run dev:frontend` | รันเว็บอย่างเดียว |
| `npm.cmd run typecheck` | ตรวจ TypeScript ทั้งสองส่วน |
| `npm.cmd test` | ทดสอบ API (ไม่ต้องมี DB) |
| `npm.cmd run build` | Compile backend และ build frontend |
| `npm.cmd run db:init` | สร้างตาราง PostgreSQL สำหรับตัวอย่าง |

ถ้ามี port conflict ให้ปรับ `PORT` และ `VITE_API_PROXY_TARGET` ให้ตรงกัน ถ้า frontend เปลี่ยน port ให้แก้ `WEB_ORIGIN` ด้วย

## ส่งให้เพื่อนขึ้น GitHub

สร้าง Private Repository แบบว่าง (ไม่สร้าง README, .gitignore หรือ License เพิ่มถ้าไม่ได้ต้องการ) หลังจาก `npm install` สำเร็จให้ commit `package-lock.json` ด้วย และเปลี่ยนคำสั่ง CI จาก `npm install` เป็น `npm ci`

```powershell
git init -b main
git add .
git commit -m "chore: initialize backend and frontend"
git remote add origin <repository-url>
git push -u origin main
```

เชิญเพื่อนใน Settings → Collaborators แล้วให้ทุกคน clone และแยก feature branch ตามงานที่รับผิดชอบ อ่าน [TEAM-WORKFLOW](docs/TEAM-WORKFLOW.md) และ [API contract](docs/API.md) เพื่อใช้เป็นข้อตกลงของทีม

## ก่อนใช้งานจริง

ตัวอย่างนี้ยังไม่มีระบบ Authentication หรือ Authorization และทุกคนที่เข้าถึง API จะเห็น Tasks เดียวกัน จึงไม่ควรเปิดให้ใช้งานสาธารณะหรือเก็บข้อมูลจริงก่อนเพิ่มสิทธิ์ผู้ใช้ ระบบจำกัด request, logging/monitoring, TLS, backup และ security review. อย่า commit `.env` และอย่าเก็บ secret ใน `VITE_*`

หาก deploy ใช้ `NODE_ENV=production`, `DATABASE_MODE=postgres`, `DATABASE_URL`, `WEB_ORIGIN` จริง และตั้ง HOST ให้เหมาะสม (เช่น `0.0.0.0` ใน container) จากนั้นรัน `npm run build` และ `npm run start:backend`; deploy `frontend/dist` ผ่าน static hosting ที่รองรับ SPA fallback พร้อมกำหนด `VITE_API_BASE_URL` ก่อน build หรือใช้ reverse proxy `/api` บนโดเมนเดียวกัน

## สถานะการตรวจสอบ

ตรวจ JSON, npm workspace, syntax ของไฟล์ .ts/.cjs และ smoke test CRUD ของ Memory Repository ผ่านแล้ว มี API tests และ CI ที่พร้อมรัน การติดตั้ง dependencies และ full build/runtime ยังไม่ได้ยืนยันในสภาพแวดล้อมที่จัดทำเพราะ npm registry ไม่สามารถ resolve ได้ ให้ทดสอบ `npm install`, `npm run typecheck`, `npm test`, `npm run build` และเปิดเว็บบนเครื่องที่เข้าถึง npm ได้ก่อนส่งต่อให้ทีม
