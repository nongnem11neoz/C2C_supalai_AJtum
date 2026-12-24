"use client";
import Link from "next/link";
import { Alert, Box, Button, Typography } from "@mui/material";
import { useQuery } from "@tanstack/react-query";
import { api } from "@/lib/api-client";
import type { components } from "@/lib/api-types";
import { probationDay, thaiDate } from "@/lib/date";
import { ErrorState } from "@/components/ErrorState";
import { LoadingState } from "@/components/LoadingState";
import { StageStepper } from "@/components/StageStepper";

type MeHomeData = components["schemas"]["MeHomeResponse"];
type DocumentView = components["schemas"]["DocumentView"];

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
            เริ่มงาน {thaiDate(h.startDate)} (อีก {h.daysUntilStart} วัน) · เตรียมของให้แล้ว {h.preparedCount} จาก {h.totalCount} อย่าง
          </Typography>
        </>
      ) : (
        <Typography variant="h5" component="h1" sx={{ mt: 3 }}>สวัสดี {h.name} {h.dayNo > 119 ? probationDay(h.dayNo) : `วันนี้${probationDay(h.dayNo)}`}</Typography>
      )}
      <RemindedDocuments />
    </Box>
  );
}

/** เอกสารที่ HR เตือนแล้วแต่ยังไม่ได้ส่ง ให้เด่นขึ้นมาที่หน้าแรก (SPEC ข้อ 8.3) */
function RemindedDocuments() {
  const query = useQuery({ queryKey: ["me-documents"], queryFn: () => api<DocumentView[]>("/me/documents") });
  const reminded = query.data?.filter((d) => d.remindedOn && !d.submittedOn) ?? [];
  if (reminded.length === 0) return null;
  return (
    <Alert
      severity="warning"
      sx={{ mt: 2 }}
      action={<Button component={Link} href="/me/documents" color="inherit" size="small">ไปหน้าเอกสาร</Button>}
    >
      HR เตือนให้ส่ง: {reminded.map((d) => d.name).join(", ")}
    </Alert>
  );
}
