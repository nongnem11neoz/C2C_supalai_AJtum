# ทำงานเป็นทีมบน GitHub

- สร้าง Issue อธิบายขอบเขตและ acceptance criteria ของแต่ละฟีเจอร์
- แบ่งงานตาม Feature ไม่ให้หลายคนแก้ไฟล์เดียวกันโดยไม่คุยก่อน
- ตกลง API Method, URL, request/response และ model ก่อนเริ่มงาน เพื่อให้ frontend/backend ทำพร้อมกันได้

| ตัวอย่างงาน | Branch | ไฟล์ที่ดูแล |
| --- | --- | --- |
| Login/Auth | `feature/auth` | `backend/src/features/auth/`, `frontend/src/features/auth/` |
| Dashboard | `feature/dashboard` | `frontend/src/features/dashboard/` และ API ที่เกี่ยวข้อง |
| Products | `feature/products` | `backend/src/features/products/`, `frontend/src/features/products/` |
| Integration/Database | `feature/integration` | `backend/db/`, tests และ CI |

## ก่อนเริ่มทำฟีเจอร์

```bash
git switch main
git pull origin main
git switch -c feature/products
```

เพิ่ม schemas, repository, service, routes ใน backend; mount routes ใน `backend/src/app.ts`. เพิ่ม page, API client, components เฉพาะฟีเจอร์ใน frontend; register route ใน `frontend/src/app.tsx`. Tasks เป็นตัวอย่างครบทั้ง stack ให้ลบออกหรือแทนที่เมื่อทราบ domain จริง

## ก่อนส่งงาน

```bash
npm run typecheck
npm test
npm run build
git add .
git commit -m "feat: add products feature"
git push -u origin feature/products
```

เปิด Pull Request เข้า `main` ให้เพื่อน review. อย่า merge หาก CI ไม่ผ่าน และอย่า commit `.env`, `node_modules` หรือ `dist`

### Review checklist

- [ ] ฟีเจอร์อยู่ใน folder ที่รับผิดชอบ
- [ ] API ตรงกับ contract และ validate input ฝั่ง server
- [ ] ใช้ parameterized SQL หรือ query builder ไม่ต่อ input ผู้ใช้เป็น SQL
- [ ] เพิ่ม tests และ docs
- [ ] CI ผ่านก่อน merge
- [ ] เพื่อน review อย่างน้อยหนึ่งคน
