"use client";
import Link from "next/link";
import { Box, Button, Paper, Typography } from "@mui/material";
import { probationDay, thaiDate } from "@/lib/date";
import { useMe } from "@/lib/session";
import { ErrorState } from "@/components/ErrorState";
import { LoadingState } from "@/components/LoadingState";
import { StateLabel } from "@/components/StateLabel";
import { brand } from "@/theme/theme";
import { nextTalkText, useMarkFeedbackRead, useProgress, verdictState, verdictText } from "./progressApi";

/**
 * การ์ด "ตอนนี้คุณอยู่ตรงไหน" บนหน้าแรกของพนักงานใหม่ เปิดมาแล้วต้องรู้ทันที 3 เรื่อง:
 * วันที่เท่าไรของ 119, หัวหน้าว่ายังไงครั้งล่าสุด และจะได้คุยกับหัวหน้าอีกเมื่อไร
 * แสดงฟีดแบ็กแล้วถือว่าอ่านแล้ว (decisions Phase 4 ข้อ 2)
 */
export function WhereYouAreCard() {
  const { data: me } = useMe();
  const query = useProgress(me?.newHireId);
  const latest = query.data?.latestFeedback;
  useMarkFeedbackRead(latest && !latest.readOn ? [latest.periodId] : [], me?.role === "new_hire");

  if (!me?.newHireId || query.isPending) return <LoadingState />;
  if (query.isError) return <ErrorState error={query.error} onRetry={() => query.refetch()} />;
  const p = query.data;

  return (
    <Paper variant="outlined" component="section" sx={{ p: 2, my: 2, borderColor: brand.gold }}>
      <Typography variant="h6" component="h2">ตอนนี้คุณอยู่ตรงไหน</Typography>
      <Box sx={{ display: "grid", gridTemplateColumns: { xs: "1fr", sm: "repeat(3, 1fr)" }, gap: 2, mt: 1.5 }}>
        <Fact label="วันทำงาน">
          {p.dayNo > 119 ? (
            // ทดลองงานจบแล้ว ไม่นับวันต่อ
            <Typography sx={{ fontSize: 23, fontWeight: 600 }}>ครบ 119 วันแล้ว</Typography>
          ) : p.dayNo >= 1 ? (
            <>
              <Typography sx={{ fontSize: 23, fontWeight: 600 }}>วันที่ {p.dayNo} <Typography component="span" color="text.secondary">ของ 119</Typography></Typography>
              <Typography color="text.secondary" sx={{ fontSize: 13 }}>รอบ {p.currentPeriodNo} จาก {p.periods.length} รอบ</Typography>
            </>
          ) : (
            <Typography sx={{ fontSize: 17, fontWeight: 600 }}>เริ่มงาน {thaiDate(p.startDate)}</Typography>
          )}
        </Fact>
        <Fact label="คุยกับหัวหน้าครั้งถัดไป">
          {p.nextTalk ? (
            <Typography sx={{ fontSize: 17, fontWeight: 600 }}>{nextTalkText(p.nextTalk)}</Typography>
          ) : (
            <Typography color="text.secondary">ไม่มีนัดที่เหลือ</Typography>
          )}
        </Fact>
        <Fact label="ฟีดแบ็กล่าสุดจากหัวหน้า">
          {latest ? (
            <>
              <Typography>รอบ {latest.periodNo} · <StateLabel state={verdictState(latest.verdict)} label={verdictText[latest.verdict]} /></Typography>
              <Typography color="text.secondary" sx={{ fontSize: 13 }}>ให้เมื่อ {thaiDate(latest.givenOn)}</Typography>
            </>
          ) : (
            <Typography>ยังไม่มี จะได้รับครั้งแรก {thaiDate(p.firstFeedbackOn)}</Typography>
          )}
        </Fact>
      </Box>
      {latest && (
        <Box sx={{ mt: 2, p: 1.5, borderRadius: 2, bgcolor: "background.default", border: 1, borderColor: "divider" }}>
          <Typography>หัวหน้าบอกว่า: {latest.message}</Typography>
          {latest.nextStep && <Typography sx={{ mt: 0.5, fontWeight: 500 }}>ขั้นต่อไป: {latest.nextStep}</Typography>}
        </Box>
      )}
      <Button component={Link} href="/me/goals" variant="outlined" sx={{ mt: 2 }}>ดูเป้าหมายและเขียนอัปเดต</Button>
    </Paper>
  );
}

function Fact({ label, children }: { label: string; children: React.ReactNode }) {
  return (
    <Box>
      <Typography color="text.secondary" sx={{ fontSize: 13 }}>{label}</Typography>
      {children}
    </Box>
  );
}
