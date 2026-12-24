"use client";
import { Box, Paper, Typography } from "@mui/material";
import { LoadingState } from "@/components/LoadingState";
import { ErrorState } from "@/components/ErrorState";
import { useAlerts } from "./alertsApi";
import { AlertRow } from "./AlertRow";

/** แจ้งเตือนที่ต้องจัดการ บนสุดของ /hr และ /manager เรียงเรื่องที่รอนานสุดก่อน (API เรียงให้) */
export function AlertsCard() {
  const q = useAlerts();
  return (
    <Paper variant="outlined" component="section" aria-labelledby="alerts-title" sx={{ p: 2, mb: 2, borderColor: "primary.main" }}>
      <Typography id="alerts-title" variant="h6" component="h2" sx={{ mb: 1 }}>
        แจ้งเตือนที่ต้องจัดการ{q.data && q.data.length > 0 ? ` (${q.data.length})` : ""}
      </Typography>
      {q.isPending && <LoadingState />}
      {q.isError && <ErrorState error={q.error} onRetry={() => q.refetch()} />}
      {q.data?.length === 0 && <Typography color="text.secondary">ตอนนี้ไม่มีเรื่องค้าง</Typography>}
      {q.data && q.data.length > 0 && (
        <Box component="ul" sx={{ listStyle: "none", m: 0, p: 0 }}>
          {q.data.map((a, i) => (
            <Box component="li" key={a.id} sx={{ py: 1.5, borderTop: i ? 1 : 0, borderColor: "divider" }}>
              <AlertRow alert={a} />
            </Box>
          ))}
        </Box>
      )}
    </Paper>
  );
}
