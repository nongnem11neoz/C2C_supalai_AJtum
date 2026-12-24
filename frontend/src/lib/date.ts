// ใช้ timeZone UTC ทั้งตอนอ่านและตอนแสดง วันที่จะได้ไม่เลื่อนตามเขตเวลาของเครื่อง
const formatter = new Intl.DateTimeFormat("th-TH-u-ca-buddhist", {
  weekday: "short",
  day: "numeric",
  month: "short",
  year: "numeric",
  timeZone: "UTC",
});

/** วันที่รูปแบบ "2027-01-18" ที่เป็นวันจริง ช่องวันที่ของเบราว์เซอร์ส่งค่าระหว่างพิมพ์ปีมาได้ เช่น "0202-01-18" หรือปี 6 หลัก */
export const isIsoDate = (value: string) =>
  /^\d{4}-\d{2}-\d{2}$/.test(value) && !Number.isNaN(new Date(`${value}T00:00:00Z`).getTime());

/** "2027-01-18" เป็น "จันทร์ 18 ม.ค. 2570" ตามรูปแบบของเบราว์เซอร์ ค่าที่ไม่ใช่วันที่คืนข้อความเดิม หน้าจะได้ไม่พัง */
export const thaiDate = (iso: string) => (isIsoDate(iso) ? formatter.format(new Date(`${iso}T00:00:00Z`)) : iso);

const shortFormatter = new Intl.DateTimeFormat("th-TH-u-ca-buddhist", { day: "numeric", month: "short", timeZone: "UTC" });

/** วันที่เท่าไรของ 119 วัน เกินวันที่ 119 ทดลองงานจบแล้ว เขียน "ครบ 119 วันแล้ว" ไม่นับต่อ (SPEC ข้อ 8.1) */
export const probationDay = (dayNo: number) => (dayNo > 119 ? "ครบ 119 วันแล้ว" : `วันที่ ${dayNo} ของ 119`);

/** "2027-01-18" เป็น "18 ม.ค." ใช้ในปุ่มที่ที่แคบ */
export const shortThaiDate = (iso: string) => (isIsoDate(iso) ? shortFormatter.format(new Date(`${iso}T00:00:00Z`)) : iso);
