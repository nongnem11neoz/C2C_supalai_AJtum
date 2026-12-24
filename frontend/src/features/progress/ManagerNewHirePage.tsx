"use client";
import { useState } from "react";
import { Box, Button, Paper, Typography } from "@mui/material";
import { useQuery } from "@tanstack/react-query";
import { api } from "@/lib/api-client";
import type { components } from "@/lib/api-types";
import { probationDay, thaiDate } from "@/lib/date";
import { ErrorState } from "@/components/ErrorState";
import { LoadingState } from "@/components/LoadingState";
import { StateLabel } from "@/components/StateLabel";
import { BuddyPickerButton } from "@/features/people/BuddyPickerButton";
import { FeedbackForm } from "./FeedbackForm";
import { GoalList } from "./GoalEditor";
import { MilestoneList } from "./MilestoneList";
import { ProgressTimeline } from "./ProgressTimeline";
import { nextTalkText, periodRange, type Progress, useProgress } from "./progressApi";

type Detail = components["schemas"]["NewHireDetail"];

/** หน้าลูกทีมใหม่ 1 คนของหัวหน้า: เตรียมก่อนวันแรก เป้าหมาย ฟีดแบ็ก นัดสำคัญ และรอบก่อนหน้า */
export function ManagerNewHirePage({ newHireId }: { newHireId: string }) {
  // ข้อมูลพื้นฐานใช้ key เดียวกับ NewHireHeader ของคน A เพราะเป็น endpoint เดียวกัน ข้อมูลชุดเดียวกัน
  const detail = useQuery({ queryKey: ["new-hires", newHireId], queryFn: () => api<Detail>(`/new-hires/${newHireId}`) });
  const progress = useProgress(newHireId);
  if (detail.isPending || progress.isPending) return <LoadingState />;
  if (detail.isError) return <ErrorState error={detail.error} onRetry={() => detail.refetch()} />;
  if (progress.isError) return <ErrorState error={progress.error} onRetry={() => progress.refetch()} />;
  const d = detail.data;
  const p = progress.data;

  return (
    <>
      <Box component="section" sx={{ my: 2 }}>
        <Typography variant="h5" component="h1">{d.name} <Typography component="span" color="text.secondary">({d.fullName})</Typography></Typography>
        <Typography color="text.secondary">
          {d.position} · {d.started ? probationDay(p.dayNo) : `เริ่มงาน ${thaiDate(d.startDate)}`}
          {p.nextTalk ? ` · คุยครั้งถัดไป ${nextTalkText(p.nextTalk)}` : ""}
        </Typography>
        <Typography color="text.secondary" sx={{ fontSize: 13 }}>ติดต่อ {d.email} · {d.phone}</Typography>
      </Box>
      {!d.started && <PrepBox detail={d} />}
      <GoalsSection progress={p} position={d.position} />
      <FeedbackForm progress={p} />
      <Paper variant="outlined" component="section" sx={{ p: 2, my: 2 }}>
        <Typography variant="h6" component="h2">นัดสำคัญ 3 นัด</Typography>
        <MilestoneList milestones={p.milestones} today={p.today} editable name={p.newHireName} />
      </Paper>
      <ProgressTimeline newHireId={newHireId} title="เส้นเวลารอบก่อนหน้า" withMilestones={false} />
    </>
  );
}

const prepHints: Record<string, string> = {
  buddy: "เลือกคนในทีมที่ช่วยตอบเรื่องทั่วไป",
  first_goal: "ใส่เป้าหมายรอบ 1 อย่างน้อย 1 ข้อ ในกล่องเป้าหมายด้านล่าง",
  first_task: "ติ๊ก \"ใช้เป็นงานชิ้นแรกของวันแรก\" ที่เป้าหมายรอบ 1",
};

/** ก่อนวันเริ่มงาน หัวหน้าต้องเตรียม 3 อย่าง สถานะเปลี่ยนเองตามข้อมูลจริง (ChecklistSync ฝั่ง API) */
function PrepBox({ detail }: { detail: Detail }) {
  const done = detail.managerTasks.filter((t) => t.status === "done").length;
  return (
    <Paper variant="outlined" component="section" sx={{ p: 2, my: 2, borderColor: "primary.main" }}>
      <Typography variant="h6" component="h2">ก่อนวันแรก ต้องเตรียม 3 อย่าง</Typography>
      <Typography color="text.secondary">เตรียมแล้ว {done} จาก {detail.managerTasks.length} อย่าง · {detail.name}เริ่มงาน {thaiDate(detail.startDate)}</Typography>
      {detail.managerTasks.map((t) => (
        <Box key={t.code} sx={{ display: "flex", gap: 1, alignItems: "center", flexWrap: "wrap", py: 1, borderBottom: 1, borderColor: "divider" }}>
          <StateLabel state={t.status === "done" ? "ready" : t.isLate ? "blocked" : "at_risk"} label={t.status === "done" ? "เตรียมแล้ว" : "ยังไม่ได้เตรียม"} />
          <Box sx={{ flex: 1, minWidth: 200 }}>
            <Typography sx={{ fontWeight: 500 }}>{t.name}</Typography>
            <Typography color="text.secondary" sx={{ fontSize: 13 }}>
              {t.code === "buddy" && detail.buddy ? `Buddy ตอนนี้: ${detail.buddy.name}` : prepHints[t.code] ?? ""}
              {t.status !== "done" ? ` · ต้องเริ่มภายใน ${thaiDate(t.startBy)}` : ""}
            </Typography>
          </Box>
          {t.code === "buddy" && <BuddyPickerButton newHireId={detail.id} />}
          {t.code !== "buddy" && t.status !== "done" && (
            <Button size="small" variant="outlined" href="#goals">ไปที่เป้าหมายรอบ 1</Button>
          )}
        </Box>
      ))}
    </Paper>
  );
}

/** เป้าหมายรอบปัจจุบันกับรอบถัดไป (2 รอบที่แก้ได้) และสิ่งที่พนักงานใหม่เขียนในรอบปัจจุบัน */
function GoalsSection({ progress: p, position }: { progress: Progress; position: string }) {
  const [shownNo, setShownNo] = useState(p.currentPeriodNo);
  const editableNos = [p.currentPeriodNo, p.currentPeriodNo + 1].filter((no) => p.periods.some((x) => x.no === no));
  const period = p.periods.find((x) => x.no === shownNo) ?? p.periods.find((x) => x.no === p.currentPeriodNo)!;
  const name = p.newHireName;

  return (
    <Paper variant="outlined" component="section" id="goals" sx={{ p: 2, my: 2, scrollMarginTop: 80 }}>
      <Typography variant="h6" component="h2">เป้าหมาย</Typography>
      <Box role="group" aria-label="เลือกรอบ" sx={{ display: "flex", gap: 1, mt: 1, flexWrap: "wrap" }}>
        {editableNos.map((no) => (
          <Button key={no} size="small" variant={no === period.no ? "contained" : "outlined"} aria-pressed={no === period.no} onClick={() => setShownNo(no)}>
            รอบ {no}{no === p.currentPeriodNo ? (p.periods.find((x) => x.no === no)!.hasStarted ? " (รอบนี้)" : " (รอบแรก)") : " (รอบถัดไป)"}
          </Button>
        ))}
      </Box>
      <Typography color="text.secondary" sx={{ fontSize: 13, mt: 1 }}>{periodRange(period)} · ใส่ได้ 1–3 ข้อ</Typography>
      <GoalList period={period} position={position} editable canTick />
      {period.hasStarted && (
        <Box sx={{ mt: 2, p: 1.5, bgcolor: "background.default", borderRadius: 2, border: 1, borderColor: "divider" }}>
          <Typography sx={{ fontWeight: 600 }}>{name}เขียนในรอบ {period.no}</Typography>
          {period.update ? (
            <>
              <Typography>ทำเสร็จ: {period.update.finished}</Typography>
              <Typography>ติดเรื่อง: {period.update.stuckWith ?? "ไม่ได้บอกว่าติดอะไร"}</Typography>
            </>
          ) : (
            <Typography color="text.secondary">{name}ยังไม่ได้เขียนอัปเดตของรอบนี้</Typography>
          )}
        </Box>
      )}
    </Paper>
  );
}
