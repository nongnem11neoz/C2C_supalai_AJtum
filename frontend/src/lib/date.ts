// ใช้ timeZone UTC ทั้งตอนอ่านและตอนแสดง วันที่จะได้ไม่เลื่อนตามเขตเวลาของเครื่อง
const formatter = new Intl.DateTimeFormat("th-TH-u-ca-buddhist", {
  weekday: "short",
  day: "numeric",
  month: "short",
  year: "numeric",
  timeZone: "UTC",
});

/** "2027-01-18" เป็น "จันทร์ 18 ม.ค. 2570" ตามรูปแบบของเบราว์เซอร์ */
export const thaiDate = (iso: string) => formatter.format(new Date(`${iso}T00:00:00Z`));
