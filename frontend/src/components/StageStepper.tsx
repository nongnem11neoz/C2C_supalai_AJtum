"use client";
import { Box, Typography } from "@mui/material";
import { brand } from "@/theme/theme";

// ขั้นที่ 5 ใช้คำว่า "ครบ" ไม่ใช่ "ผ่าน" เพราะระบบไม่ได้เก็บผลทดลองงาน
const stages = ["เตรียมตัว", "วันแรก", "เข้าทีม", "ลงมือจริง", "ครบทดลองงาน"];

/** แถบ 5 ขั้นบนหน้าแรกของพนักงานใหม่ stage คือ 1 ถึง 5 ที่ API คิดจากวันที่ */
export function StageStepper({ stage }: { stage: number }) {
  return (
    <Box component="ol" aria-label="ขั้นของการเริ่มงาน" sx={{ display: "flex", gap: 0.5, p: 0, m: 0, listStyle: "none" }}>
      {stages.map((name, i) => {
        const no = i + 1;
        const current = no === stage;
        const passed = no < stage;
        return (
          <Box
            component="li"
            key={name}
            aria-current={current ? "step" : undefined}
            sx={{
              flex: 1,
              minWidth: 0,
              textAlign: "center",
              py: 1,
              borderTop: 3,
              borderColor: current || passed ? brand.gold : "divider",
            }}
          >
            <Typography sx={{ fontSize: 13, fontWeight: current ? 600 : 400, color: current ? brand.goldText : "text.secondary" }}>
              {no}. {name}
            </Typography>
          </Box>
        );
      })}
    </Box>
  );
}
