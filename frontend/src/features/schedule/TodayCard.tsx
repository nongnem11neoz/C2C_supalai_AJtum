"use client";
import Link from "next/link";
import { Box, Link as MuiLink, Paper, Typography } from "@mui/material";
import { thaiDate } from "@/lib/date";
import { ErrorState } from "@/components/ErrorState";
import { LoadingState } from "@/components/LoadingState";
import { brand } from "@/theme/theme";
import { hhmm, timeRange, useSchedule, type ScheduleItem } from "./scheduleApi";

const SCHEDULE_PATH = "/me/schedule";

/**
 * การ์ด "วันนี้" บนหน้าแรกของพนักงานใหม่ อยู่ใต้หัวข้อ "สวัสดี..." เปิดมาต้องรู้ทันทีว่าวันนี้ทำอะไร ที่ไหน กี่โมง
 * ก่อนเริ่มงานบอกวันแรก, วันที่ไม่มีรายการบอกนัดถัดไป, จบเดือนแรกแล้วเหลือบรรทัดเดียว (decisions Phase 7 ข้อ 7)
 */
export function TodayCard() {
  const q = useSchedule();
  if (q.isPending) return <LoadingState />;
  if (q.isError) return <ErrorState error={q.error} onRetry={() => q.refetch()} />;
  const d = q.data;

  if (d.isFinished) {
    return (
      <Box component="section" sx={{ my: 2, px: 2, py: 1.25, border: 1, borderColor: "divider", borderRadius: 2, display: "flex", flexWrap: "wrap", gap: 1, alignItems: "baseline" }}>
        <Typography>ตารางเดือนแรกจบแล้ว</Typography>
        <MuiLink component={Link} href={SCHEDULE_PATH}>ดูสรุปเดือนแรก</MuiLink>
      </Box>
    );
  }

  const beforeStart = d.today < d.startDate;
  return (
    <Paper variant="outlined" component="section" sx={{ p: 2, my: 2, borderColor: brand.gold }}>
      {beforeStart && d.nextItem ? (
        <>
          <Typography variant="h6" component="h2">วันแรกของคุณ</Typography>
          <Typography sx={{ fontSize: 17, fontWeight: 600, mt: 0.5 }}>{thaiDate(d.nextItem.date)} เริ่ม {hhmm(d.nextItem.startTime)}</Typography>
          <Typography>ที่ {d.nextItem.place} · {d.nextItem.title}</Typography>
        </>
      ) : (
        <>
          <Typography variant="h6" component="h2">วันนี้ · {thaiDate(d.today)}</Typography>
          {d.todayItems.length > 0 ? (
            <Box component="ul" sx={{ listStyle: "none", m: 0, mt: 1, p: 0, display: "grid", gap: 1 }}>
              {d.todayItems.map((i) => <TodayLine key={i.id} item={i} />)}
            </Box>
          ) : (
            <>
              <Typography sx={{ mt: 0.5 }}>วันนี้ไม่มีนัดในตาราง</Typography>
              {d.nextItem && (
                <Typography color="text.secondary">
                  นัดถัดไป: {thaiDate(d.nextItem.date)} {hhmm(d.nextItem.startTime)} · {d.nextItem.title} · {d.nextItem.place}
                </Typography>
              )}
            </>
          )}
        </>
      )}
      <MuiLink component={Link} href={SCHEDULE_PATH} sx={{ display: "inline-block", mt: 1.5 }}>ดูตารางเดือนแรก</MuiLink>
    </Paper>
  );
}

function TodayLine({ item }: { item: ScheduleItem }) {
  return (
    <Box component="li" sx={{ display: "grid", gridTemplateColumns: { xs: "1fr", sm: "110px 1fr" }, columnGap: 1.5 }}>
      <Typography sx={{ fontWeight: 600 }}>{timeRange(item)}</Typography>
      <Box>
        <Typography>{item.title}</Typography>
        <Typography color="text.secondary" sx={{ fontSize: 13 }}>{item.place}</Typography>
      </Box>
    </Box>
  );
}
