"use client";
import { useState } from "react";
import { Alert, Box, Button, MenuItem, Paper, TextField, Typography } from "@mui/material";
import { api } from "@/lib/api-client";
import { thaiDate } from "@/lib/date";
import { useMe } from "@/lib/session";
import { ErrorState } from "@/components/ErrorState";
import { LoadingState } from "@/components/LoadingState";
import { GoalList } from "./GoalEditor";
import { ProgressTimeline } from "./ProgressTimeline";
import { fieldError, periodRange, type Period, type Progress, useMarkFeedbackRead, useProgress, useSave } from "./progressApi";

/** /me/goals: เป้าหมายรอบนี้ ฟอร์มอัปเดต และเส้นเวลาฟีดแบ็กกับนัดสำคัญ เปิดหน้านี้แล้วถือว่าอ่านฟีดแบ็กทุกรอบแล้ว */
export function GoalsPage() {
  const { data: me } = useMe();
  const query = useProgress(me?.newHireId);
  const unread = query.data?.periods.filter((p) => p.feedback && !p.feedback.readOn).map((p) => p.id) ?? [];
  useMarkFeedbackRead(unread, me?.role === "new_hire");

  if (!me?.newHireId || query.isPending) return <LoadingState />;
  if (query.isError) return <ErrorState error={query.error} onRetry={() => query.refetch()} />;
  const p = query.data;
  const current = p.periods.find((x) => x.no === p.currentPeriodNo)!;

  return (
    <>
      <Typography variant="h5" component="h1" sx={{ mt: 2 }}>เป้าหมายและฟีดแบ็ก</Typography>
      <Typography color="text.secondary">
        {current.hasStarted ? `รอบ ${current.no} · ${periodRange(current)}` : `รอบแรกเริ่ม ${thaiDate(current.startsOn)}`}
      </Typography>
      <Paper variant="outlined" component="section" sx={{ p: 2, my: 2 }}>
        <Typography variant="h6" component="h2">เป้าหมายรอบ {current.no}</Typography>
        <Typography color="text.secondary" sx={{ fontSize: 13, mb: 1 }}>หัวหน้าเป็นคนตั้ง ทำเสร็จแล้วติ๊กได้เลย</Typography>
        <GoalList period={current} editable={false} canTick />
      </Paper>
      <UpdateSection progress={p} />
      <ProgressTimeline newHireId={p.newHireId} title="เส้นเวลาฟีดแบ็กและนัดสำคัญ" />
    </>
  );
}

/** เขียนอัปเดตได้ทุกรอบที่เริ่มแล้วและยังไม่ได้ฟีดแบ็ก เริ่มที่รอบปัจจุบัน */
function UpdateSection({ progress: p }: { progress: Progress }) {
  const open = p.periods.filter((x) => x.hasStarted && !x.feedback);
  const [chosenNo, setChosenNo] = useState<number | null>(null);
  const period = open.find((x) => x.no === (chosenNo ?? p.currentPeriodNo)) ?? open.at(-1);

  return (
    <Paper variant="outlined" component="section" sx={{ p: 2, my: 2 }}>
      <Typography variant="h6" component="h2">อัปเดตถึงหัวหน้า</Typography>
      {!period ? (
        <Typography color="text.secondary" sx={{ mt: 1 }}>
          {p.periods[0].hasStarted ? "ทุกรอบที่เริ่มแล้วได้ฟีดแบ็กแล้ว รอรอบถัดไป" : `เขียนอัปเดตได้ตั้งแต่วันแรกของรอบ 1 (${thaiDate(p.periods[0].startsOn)})`}
        </Typography>
      ) : (
        <>
          {/* ไม่กว้างเกินจอ ชื่อรอบยาวตัดด้วย ... ในช่อง และขึ้นบรรทัดใหม่ในรายการ (decisions Phase 10 ข้อ 3) */}
          {open.length > 1 && (
            <TextField
              select size="small" label="รอบ" value={period.no} sx={{ mt: 1.5, minWidth: 260, maxWidth: "100%" }}
              onChange={(e) => setChosenNo(Number(e.target.value))}
              slotProps={{ select: { MenuProps: { slotProps: { paper: { sx: { maxWidth: "calc(100vw - 32px)" } } } } } }}
            >
              {open.map((x) => <MenuItem key={x.id} value={x.no} sx={{ whiteSpace: "normal" }}>รอบ {x.no} ({periodRange(x)})</MenuItem>)}
            </TextField>
          )}
          <UpdateForm key={period.id} period={period} />
        </>
      )}
    </Paper>
  );
}

function UpdateForm({ period }: { period: Period }) {
  const [finished, setFinished] = useState(period.update?.finished ?? "");
  const [stuckWith, setStuckWith] = useState(period.update?.stuckWith ?? "");
  const [tried, setTried] = useState(false);
  const [savedOnce, setSavedOnce] = useState(false);
  const save = useSave(() => api(`/periods/${period.id}/update`, "PUT", { finished, stuckWith }), () => setSavedOnce(true));
  const tooShort = finished.trim().length < 10;

  return (
    <Box sx={{ mt: 1.5 }}>
      <Typography color="text.secondary" sx={{ fontSize: 13 }}>รอบ {period.no} ครบกำหนด {thaiDate(period.dueOn)} แก้ได้จนกว่าหัวหน้าจะให้ฟีดแบ็กรอบนี้</Typography>
      <TextField
        fullWidth multiline rows={3} label="รอบนี้ทำอะไรเสร็จ" value={finished} sx={{ mt: 1.5 }}
        onChange={(e) => setFinished(e.target.value)}
        slotProps={{ htmlInput: { maxLength: 500 } }}
        error={(tried && tooShort) || !!fieldError(save.error, "finished")}
        helperText={fieldError(save.error, "finished") ?? "10–500 ตัวอักษร"}
      />
      <TextField
        fullWidth multiline rows={2} label="ติดเรื่องอะไร (ไม่บังคับ)" value={stuckWith} sx={{ mt: 1.5 }}
        onChange={(e) => setStuckWith(e.target.value)}
        slotProps={{ htmlInput: { maxLength: 300 } }}
        error={!!fieldError(save.error, "stuckWith")}
        helperText={fieldError(save.error, "stuckWith") ?? "ไม่เกิน 300 ตัวอักษร"}
      />
      {tried && tooShort && <Alert severity="warning" sx={{ mt: 1.5 }}>ยังส่งไม่ได้ ขาด: รอบนี้ทำอะไรเสร็จ (อย่างน้อย 10 ตัวอักษร)</Alert>}
      {save.isError && <Alert severity="error" sx={{ mt: 1.5 }}>{save.error.message}</Alert>}
      {savedOnce && !save.isPending && !save.isError && <Alert severity="success" sx={{ mt: 1.5 }}>บันทึกอัปเดตรอบ {period.no} แล้ว หัวหน้าเห็นแล้ว</Alert>}
      <Button variant="contained" sx={{ mt: 1.5 }} disabled={save.isPending} onClick={() => { setTried(true); if (!tooShort) save.mutate(undefined); }}>
        {save.isPending ? "กำลังบันทึก..." : period.update ? `บันทึกอัปเดตรอบ ${period.no} ที่แก้` : `ส่งอัปเดตรอบ ${period.no}`}
      </Button>
      <Typography color="text.secondary" sx={{ fontSize: 13, mt: 1 }}>หัวหน้าและ HR เห็นข้อความนี้</Typography>
    </Box>
  );
}
