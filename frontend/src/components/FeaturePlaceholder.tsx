"use client";
import { Box, Typography } from "@mui/material";

/**
 * กล่องว่างที่มีชื่อกำกับ ใช้แทน component ที่เจ้าของฟีเจอร์ยังไม่ได้ทำ
 * เจ้าของมาเติมในโฟลเดอร์ features/ ของตัวเอง โดยไม่ต้องแก้ไฟล์ใน app/
 */
export function FeaturePlaceholder({ name, phase }: { name: string; phase: number }) {
  return (
    <Box sx={{ border: "1px dashed", borderColor: "divider", borderRadius: 2, p: 2, my: 2, color: "text.secondary" }}>
      <Typography sx={{ fontWeight: 500 }}>{name}</Typography>
      <Typography variant="body2">ยังไม่ได้ทำ จะมาใน Phase {phase}</Typography>
    </Box>
  );
}
