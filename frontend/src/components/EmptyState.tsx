"use client";
import { Box, Typography } from "@mui/material";
import type { ReactNode } from "react";

/** ไม่มีข้อมูลให้แสดง บอกให้ชัดว่าว่างจริง ไม่ใช่โหลดไม่ขึ้น */
export function EmptyState({ message, action }: { message: string; action?: ReactNode }) {
  return (
    <Box sx={{ py: 4, textAlign: "center", color: "text.secondary" }}>
      <Typography>{message}</Typography>
      {action && <Box sx={{ mt: 2 }}>{action}</Box>}
    </Box>
  );
}
