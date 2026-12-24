"use client";
import { Box, CircularProgress, Typography } from "@mui/material";

/** ระหว่างรอข้อมูล */
export function LoadingState({ label = "กำลังโหลด" }: { label?: string }) {
  return (
    <Box role="status" sx={{ display: "flex", alignItems: "center", gap: 1.5, py: 4, color: "text.secondary" }}>
      <CircularProgress size={20} />
      <Typography>{label}</Typography>
    </Box>
  );
}
