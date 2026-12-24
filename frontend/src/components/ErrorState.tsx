"use client";
import { Alert, Button } from "@mui/material";

/** โหลดไม่สำเร็จ แสดงข้อความจาก API และมีปุ่มลองใหม่เสมอ */
export function ErrorState({ error, onRetry }: { error: unknown; onRetry: () => void }) {
  const message = error instanceof Error ? error.message : "เกิดข้อผิดพลาด ลองใหม่อีกครั้ง";
  return (
    <Alert
      severity="error"
      sx={{ my: 2 }}
      action={
        <Button color="inherit" size="small" onClick={onRetry}>
          ลองใหม่
        </Button>
      }
    >
      {message}
    </Alert>
  );
}
