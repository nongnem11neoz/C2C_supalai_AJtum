"use client";
import { Box, Typography } from "@mui/material";
import { useQuery } from "@tanstack/react-query";
import { api } from "@/lib/api-client";
import type { components } from "@/lib/api-types";
import { thaiDate } from "@/lib/date";
import { ErrorState } from "@/components/ErrorState";
import { LoadingState } from "@/components/LoadingState";
import { StageStepper } from "@/components/StageStepper";

type MeHomeData = components["schemas"]["MeHomeResponse"];

/** ส่วนบนของหน้า /me: แถบ 5 ขั้น และหัวข้อ ก่อนวันเริ่มงานบอกว่าอีกกี่วันและเตรียมของไปเท่าไรแล้ว */
export function MeHome() {
  const query = useQuery({ queryKey: ["me-home"], queryFn: () => api<MeHomeData>("/me/home") });
  if (query.isPending) return <LoadingState />;
  if (query.isError) return <ErrorState error={query.error} onRetry={() => query.refetch()} />;
  const h = query.data;

  return (
    <Box component="section" sx={{ my: 2 }}>
      <StageStepper stage={h.stage} />
      {h.daysUntilStart > 0 ? (
        <>
          <Typography variant="h5" component="h1" sx={{ mt: 3 }}>อีก {h.daysUntilStart} วันเจอกัน</Typography>
          <Typography color="text.secondary">
            เริ่มงาน {thaiDate(h.startDate)} · เตรียมของให้แล้ว {h.preparedCount} จาก {h.totalCount} อย่าง
          </Typography>
        </>
      ) : (
        <Typography variant="h5" component="h1" sx={{ mt: 3 }}>สวัสดี {h.name} วันนี้วันที่ {h.dayNo} ของ 119</Typography>
      )}
    </Box>
  );
}
