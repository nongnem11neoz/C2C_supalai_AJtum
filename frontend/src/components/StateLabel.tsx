"use client";
import { Box } from "@mui/material";
import { stateColors } from "@/theme/theme";

export type SlotState = keyof typeof stateColors;

const labels: Record<SlotState, string> = { ready: "พร้อม", at_risk: "ยังทัน ถ้าเริ่มวันนี้", blocked: "ติด" };

/** ป้ายสถานะ มีข้อความกำกับเสมอ ห้ามบอกสถานะด้วยสีอย่างเดียว */
export function StateLabel({ state, label }: { state: SlotState; label?: string }) {
  const color = stateColors[state];
  return (
    <Box
      component="span"
      sx={{ display: "inline-block", px: 1, py: 0.25, borderRadius: "6px", fontSize: 13, fontWeight: 500, color: color.text, bgcolor: color.tint }}
    >
      {label ?? labels[state]}
    </Box>
  );
}
