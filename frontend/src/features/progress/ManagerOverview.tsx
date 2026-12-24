"use client";
import Link from "next/link";
import { Box, Button, Paper, Typography } from "@mui/material";
import { useQuery } from "@tanstack/react-query";
import { api } from "@/lib/api-client";
import type { components } from "@/lib/api-types";
import { probationDay, thaiDate } from "@/lib/date";
import { EmptyState } from "@/components/EmptyState";
import { ErrorState } from "@/components/ErrorState";
import { LoadingState } from "@/components/LoadingState";
import { StateLabel } from "@/components/StateLabel";
import { useProgress, verdictState, verdictText } from "./progressApi";

type NewHireRow = components["schemas"]["NewHireRow"];

/** หน้าแรกของหัวหน้า: ลูกทีมใหม่ทุกคน แต่ละคนบอกสิ่งที่ต้องทำต่อ และปุ่มไปให้ฟีดแบ็กได้ทันที */
export function ManagerOverview() {
  // key เดียวกับตารางของ HR เพราะเป็น endpoint เดียวกัน API กรองให้เหลือเฉพาะลูกทีมเอง
  const query = useQuery({ queryKey: ["new-hires"], queryFn: () => api<NewHireRow[]>("/new-hires") });
  if (query.isPending) return <LoadingState />;
  if (query.isError) return <ErrorState error={query.error} onRetry={() => query.refetch()} />;

  return (
    <Box component="section" sx={{ my: 2 }}>
      <Typography variant="h5" component="h1">ลูกทีมใหม่</Typography>
      {query.data.length === 0 ? (
        <EmptyState message="ยังไม่มีลูกทีมใหม่" />
      ) : (
        query.data.map((row) => <NewHireCard key={row.id} row={row} />)
      )}
    </Box>
  );
}

function NewHireCard({ row }: { row: NewHireRow }) {
  const href = `/manager/new-hires/${row.id}`;
  const started = row.dayNo >= 1;
  return (
    <Paper variant="outlined" sx={{ p: 2, my: 1.5 }}>
      <Box sx={{ display: "flex", justifyContent: "space-between", gap: 2, flexWrap: "wrap", alignItems: "flex-start" }}>
        <Box sx={{ minWidth: 0 }}>
          <Typography sx={{ fontWeight: 600, fontSize: 17 }}>
            <Link href={href} style={{ color: "inherit" }}>{row.name}</Link>{" "}
            <Typography component="span" color="text.secondary">{row.position}</Typography>
          </Typography>
          {started ? (
            <>
              <Typography>{probationDay(row.dayNo)} · รอบ {row.currentPeriodNo} ครบกำหนด {thaiDate(row.currentPeriodDueOn)}</Typography>
              <Typography color="text.secondary">
                {row.name}เขียนว่าติดเรื่อง: {row.latestStuckWith ?? "ยังไม่มี"}
              </Typography>
              <FeedbackStatus row={row} />
            </>
          ) : (
            // ใส่วันที่กำกับ จำนวนวันเป็นวันปฏิทิน ส่วน HR นับวันทำการ (decisions Phase 10 ข้อ 5)
            // เลข 3 คือของที่หัวหน้าต้องเตรียม (Buddy เป้าหมาย งานชิ้นแรก) แถวนี้ไม่มีจำนวนทั้งหมดจาก API จึงคงไว้ (ข้อ 6)
            <Typography>เริ่มงาน {thaiDate(row.startDate)} (อีก {1 - row.dayNo} วัน) · เตรียมแล้ว {row.preparedCount} จาก 3 อย่าง</Typography>
          )}
        </Box>
        {started ? (
          <Button variant="contained" component={Link} href={`${href}#feedback`}>ให้ฟีดแบ็ก{row.name}</Button>
        ) : (
          <Button variant="outlined" component={Link} href={href}>เตรียม 3 อย่างให้{row.name}</Button>
        )}
      </Box>
    </Paper>
  );
}

/** รอบที่เลยกำหนดแล้วยังไม่ได้ให้ฟีดแบ็ก ใช้ข้อมูลความคืบหน้าของคนนั้น จะได้นับแบบเดียวกับหน้ารายละเอียด */
function FeedbackStatus({ row }: { row: NewHireRow }) {
  const progress = useProgress(row.id);
  const overdue = progress.data?.periods.filter((p) => p.isOverdue) ?? [];
  return (
    <Box sx={{ display: "flex", gap: 1, alignItems: "center", flexWrap: "wrap", mt: 0.5 }}>
      {overdue.length > 0 && (
        <StateLabel
          state="blocked"
          label={`ยังไม่ได้ให้ฟีดแบ็กรอบ ${overdue.map((p) => p.no).join(", ")} (ครบกำหนด ${thaiDate(overdue.at(-1)!.dueOn)})`}
        />
      )}
      {row.latestFeedback ? (
        <Typography color="text.secondary" sx={{ fontSize: 13 }}>
          ฟีดแบ็กล่าสุด รอบ {row.latestFeedback.periodNo}{" "}
          <StateLabel state={verdictState(row.latestFeedback.verdict)} label={verdictText[row.latestFeedback.verdict]} />
        </Typography>
      ) : (
        <Typography color="text.secondary" sx={{ fontSize: 13 }}>ยังไม่เคยให้ฟีดแบ็ก</Typography>
      )}
    </Box>
  );
}
