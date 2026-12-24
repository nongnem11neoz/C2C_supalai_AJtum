"use client";
import { useState } from "react";
import Link from "next/link";
import { Alert, Box, Button, Link as MuiLink, Paper, TextField, Typography } from "@mui/material";
import UndoIcon from "@mui/icons-material/Undo";
import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api } from "@/lib/api-client";
import type { components } from "@/lib/api-types";
import { isIsoDate, shortThaiDate, thaiDate } from "@/lib/date";
import { ErrorState } from "@/components/ErrorState";
import { LoadingState } from "@/components/LoadingState";
import { StateLabel } from "@/components/StateLabel";
import { brand, stateColors } from "@/theme/theme";
import { BuddyPickerButton } from "@/features/people/BuddyPickerButton";

type DayOne = components["schemas"]["DayOneResponse"];
type Slot = components["schemas"]["DayOneSlot"];
type Cause = components["schemas"]["DayOneCause"];
type Detail = components["schemas"]["NewHireDetail"];

const hhmm = (t: string) => t.slice(0, 5);

/** สถานะของวันที่กำลังลอง ready เป็น true เมื่อผลของวันนั้นมาถึงแล้ว (กดยืนยันได้) */
type TrialState = { date: string | null; loading: boolean; ready: boolean; error: string | null };

/** 240 เป็น "4 ชั่วโมง" 210 เป็น "3 ชั่วโมง 30 นาที" 30 เป็น "30 นาที" */
export function readableMinutes(total: number) {
  const hours = Math.floor(total / 60);
  const minutes = total % 60;
  if (total === 0) return "0 นาที";
  return [hours > 0 ? `${hours} ชั่วโมง` : "", minutes > 0 ? `${minutes} นาที` : ""].filter(Boolean).join(" ");
}

/**
 * หน้าซ้อมวันแรก ตัวเลขทุกตัวมาจาก API (DayOneSimulator) หน้าเว็บไม่คิดเอง
 * trialDate มีค่าเมื่อกำลังลองวันเริ่มงานอื่น ยังไม่บันทึกจนกว่าจะกดยืนยัน
 */
export function DayOnePage({ newHireId }: { newHireId: string }) {
  const [trialDate, setTrialDate] = useState<string | null>(null);
  // ผลของวันเริ่มงานจริงโหลดแยกไว้เสมอ ลองวันที่ไม่ถูกต้องแล้วหน้ายังมีผลจริงให้ดู
  // key ของสองตัวนี้ต้องไม่มีทางซ้ำกัน ไม่งั้นตอนสั่งโหลดใหม่ react-query จะใช้ queryFn ผิดตัว
  const actual = useQuery({
    queryKey: ["day-one", newHireId, "actual"],
    queryFn: () => api<DayOne>(`/new-hires/${newHireId}/day-one`),
  });
  const trial = useQuery({
    queryKey: ["day-one", newHireId, "trial", trialDate],
    // ไม่มีวันที่ลองให้ใช้ผลของวันจริงแทน จะได้ไม่มีทางส่ง ?startDate=null
    queryFn: () => api<DayOne>(`/new-hires/${newHireId}/day-one${trialDate ? `?startDate=${trialDate}` : ""}`),
    enabled: trialDate !== null,
    // ระหว่างโหลดผลของวันที่ลองใหม่ ให้คงผลเดิมไว้ หน้าจะได้ไม่กระพริบ
    placeholderData: keepPreviousData,
    retry: false,
  });

  if (actual.isPending) return <LoadingState />;
  if (actual.isError) return <ErrorState error={actual.error} onRetry={() => actual.refetch()} />;

  // ผลของวันที่ลองใช้ได้เมื่อโหลดสำเร็จ ถ้าวันนั้นไม่ถูกต้องให้แสดงผลของวันจริง
  const trialOk = trialDate !== null && !trial.isError && trial.data !== undefined;
  const d = trialOk ? trial.data! : actual.data;
  // ผลที่เห็นเป็นของวันที่ลองจริงๆ แล้ว (ไม่ใช่ผลเก่าที่คงไว้ระหว่างโหลด) ถึงจะยืนยันได้
  const trialReady = trialOk && !trial.isPlaceholderData && !trial.isFetching && trial.data!.startDate === trialDate;
  const trialState: TrialState = {
    date: trialDate,
    loading: trialDate !== null && (trial.isFetching || trial.isPlaceholderData),
    ready: trialReady,
    error: trialDate !== null && trial.isError ? trial.error.message : null,
  };
  const backLink = <MuiLink component={Link} href={`/hr/new-hires/${newHireId}`}>กลับไปหน้ารายละเอียด</MuiLink>;

  if (d.started) {
    return (
      <Box component="section" sx={{ my: 3 }}>
        <Typography variant="h5" component="h1">{d.newHireName} เริ่มงานแล้ว</Typography>
        <Typography color="text.secondary" sx={{ my: 1 }}>ถึงวันเริ่มงานแล้ว ไม่ต้องซ้อมวันแรก</Typography>
        {backLink}
      </Box>
    );
  }

  return (
    <Box component="section" sx={{ my: 3 }}>
      <Typography variant="h5" component="h1">
        {headline(d)}
      </Typography>
      <Typography color="text.secondary">
        จำลองจากสถานะตอนนี้ โดยถือว่างานที่ค้างเริ่มทำวันนี้ · เริ่มงาน {thaiDate(d.startDate)} · เหลือ {d.workdaysLeft} วันทำการ · {backLink}
      </Typography>
      {d.isTrial && (
        <Alert severity="warning" sx={{ mt: 2 }}>
          กำลังลองวันเริ่มงาน {thaiDate(d.startDate)} ยังไม่ได้บันทึก (วันเริ่มงานจริงยังเป็น {thaiDate(d.currentStartDate)})
          {trialState.loading && " · กำลังคำนวณวันที่เลือกใหม่"}
        </Alert>
      )}

      <TimeBar slots={d.slots} />

      <Box sx={{ display: "grid", gap: 3, gridTemplateColumns: { xs: "1fr", md: "minmax(0, 3fr) minmax(0, 2fr)" }, mt: 3 }}>
        <Box>
          <PeopleBox d={d} />
          <SlotList d={d} />
        </Box>
        <Box sx={{ display: "grid", gap: 2, alignContent: "start" }}>
          <CausesBox d={d} disabled={d.isTrial} />
          <TrialBox d={d} trial={trialState} setTrialDate={setTrialDate} />
        </Box>
      </Box>
    </Box>
  );
}

/**
 * หัวข้อสรุป 3 แบบ (decisions Phase 10 ข้อ 4): ติด / ไม่ติดแต่ยังต้องเตรียมให้ทัน / พร้อมครบ
 * ตัวเลขเป็นจำนวนช่วง ไม่ใช่จำนวนงาน
 */
export function headline(d: Pick<DayOne, "newHireName" | "blockedSlots" | "atRiskSlots" | "slots">) {
  if (d.blockedSlots > 0) return `ถึงวันแรก ${d.newHireName}จะติด ${d.blockedSlots} จาก ${d.slots.length} ช่วง`;
  if (d.atRiskSlots > 0) return `ไม่ติดสักช่วง แต่ยังต้องเตรียมให้ทัน ${d.atRiskSlots} ช่วง`;
  return `พร้อม ${d.slots.filter((s) => s.state === "ready").length} จาก ${d.slots.length} ช่วง`;
}

const stateText = { ready: "พร้อม", at_risk: "ยังทัน ถ้าเริ่มวันนี้", blocked: "ติด" } as const;

/** แถบเวลาของวันแรก กว้างตามจำนวนนาที สีตามสถานะ และมีข้อความกำกับสำหรับโปรแกรมอ่านหน้าจอ */
function TimeBar({ slots }: { slots: Slot[] }) {
  return (
    <Box
      role="list"
      aria-label="แถบเวลาของวันแรก"
      sx={{ display: "flex", mt: 3, border: 1, borderColor: "divider", borderRadius: 1, overflow: "hidden" }}
    >
      {slots.map((s) => {
        const color = stateColors[s.state];
        return (
          <Box
            role="listitem"
            key={s.startTime}
            aria-label={`${hhmm(s.startTime)} ${s.title} ${stateText[s.state]}`}
            sx={{
              flex: s.minutes, minWidth: 0, py: 1, textAlign: "center", fontSize: 13, fontWeight: s.state === "blocked" ? 600 : 400,
              color: color.text, bgcolor: color.tint, borderRight: 1, borderColor: "divider", "&:last-of-type": { borderRight: 0 },
              overflow: "hidden", whiteSpace: "nowrap",
            }}
          >
            {hhmm(s.startTime)}
          </Box>
        );
      })}
    </Box>
  );
}

/** กล่องคนที่รอต้อนรับ: Buddy เป้าหมายสัปดาห์แรก งานชิ้นแรก */
function PeopleBox({ d }: { d: DayOne }) {
  // ชื่อ Buddy มาจากข้อมูลพื้นฐานของพนักงานใหม่ key เดียวกับ NewHireHeader และ BuddyPickerButton (ไม่ต้องแก้ API)
  const detail = useQuery({ queryKey: ["new-hires", d.newHireId], queryFn: () => api<Detail>(`/new-hires/${d.newHireId}`) });
  const buddyName = detail.data?.buddy?.name;
  return (
    <Paper variant="outlined" sx={{ p: 2, mb: 2 }}>
      <Typography sx={{ fontWeight: 600, mb: 1 }}>คนที่รอต้อนรับ</Typography>
      <Box component="ul" sx={{ listStyle: "none", m: 0, p: 0, display: "grid", gap: 1 }}>
        {d.people.map((p) => (
          <Box component="li" key={p.code} sx={{ display: "flex", alignItems: "center", gap: 1, flexWrap: "wrap" }}>
            <Typography sx={{ minWidth: 150 }}>{p.label}</Typography>
            {p.ready
              ? <StateLabel state="ready" label={p.code === "buddy" && buddyName ? `พร้อม · ${buddyName}` : undefined} />
              : <StateLabel state="at_risk" label="ยังไม่พร้อม" />}
            {!p.ready && (p.code === "buddy"
              ? <BuddyPickerButton newHireId={d.newHireId} />
              : <Typography variant="body2" color="text.secondary">รอ{p.waitingFor}</Typography>)}
          </Box>
        ))}
      </Box>
    </Paper>
  );
}

function SlotList({ d }: { d: DayOne }) {
  const causes = new Map(d.causes.map((c) => [c.id, c]));
  return (
    <Box component="ol" aria-label="ช่วงเวลาของวันแรก" sx={{ listStyle: "none", m: 0, p: 0 }}>
      {d.slots.map((s) => (
        <Box component="li" key={s.startTime} sx={{ display: "flex", gap: 2, py: 2, borderBottom: 1, borderColor: "divider" }}>
          <Typography sx={{ width: 56, flexShrink: 0, fontWeight: 600 }}>{hhmm(s.startTime)}</Typography>
          <Box sx={{ flex: 1, minWidth: 0 }}>
            <Box sx={{ display: "flex", justifyContent: "space-between", gap: 1, flexWrap: "wrap" }}>
              <Typography sx={{ fontWeight: 600 }}>{s.title}</Typography>
              <StateLabel state={s.state} />
            </Box>
            <Typography variant="body2" color="text.secondary">{s.place} · {s.minutes} นาที</Typography>
            {s.state === "blocked" && s.causeIds.map((id) => (
              <Typography key={id} variant="body2">{causes.get(id)?.text}</Typography>
            ))}
            {s.state === "at_risk" && <Typography variant="body2">ค้าง: {s.pending.join(", ")}</Typography>}
          </Box>
        </Box>
      ))}
    </Box>
  );
}

/** เวลาที่จะเสียไป ต้นเหตุพร้อมปุ่มแก้ และทางแก้ที่ขอไว้แล้ว ระหว่างลองวันอื่นปิดปุ่มแก้ไว้ จะได้ไม่สับสนว่าแก้ของวันไหน */
function CausesBox({ d, disabled }: { d: DayOne; disabled: boolean }) {
  const client = useQueryClient();
  const refresh = () => client.invalidateQueries();
  const workaround = useMutation({
    mutationFn: ({ taskId, requested }: { taskId: string; requested: boolean }) => api(`/tasks/${taskId}/workaround`, "PUT", { requested }),
    onSuccess: refresh,
  });
  const remind = useMutation({
    mutationFn: (code: string) => api(`/new-hires/${d.newHireId}/document-reminder`, "POST", { code }),
    onSuccess: refresh,
  });
  const busy = disabled || workaround.isPending || remind.isPending;
  const error = workaround.error ?? remind.error;

  return (
    <Paper variant="outlined" sx={{ p: 2, borderColor: d.blockedSlots > 0 ? brand.gold : undefined }}>
      <Typography color="text.secondary">เวลาที่จะเสียไป</Typography>
      <Typography variant="h4" component="p" sx={{ fontWeight: 600, color: d.waitingMinutes > 0 ? stateColors.blocked.text : stateColors.ready.text }}>
        {readableMinutes(d.waitingMinutes)}
      </Typography>
      <Typography variant="body2" color="text.secondary" sx={{ mb: 2 }}>
        งานที่วันแรกต้องใช้และยังค้าง: ของ {d.pendingThings} อย่าง คน {d.pendingPeople} อย่าง
      </Typography>
      {error && <Alert severity="error" sx={{ mb: 1 }}>{error.message}</Alert>}

      {d.causes.length > 0 && <Typography sx={{ fontWeight: 600, mb: 1 }}>แก้ที่ต้นเหตุ {d.causes.length} จุด</Typography>}
      <Box sx={{ display: "grid", gap: 2 }}>
        {d.causes.map((c) => <CauseItem key={c.id} cause={c} busy={busy} onWorkaround={() => workaround.mutate({ taskId: c.taskId, requested: true })} onRemind={(code) => remind.mutate(code)} newHireName={d.newHireName} />)}
      </Box>

      {d.activeWorkarounds.length > 0 && (
        <Box sx={{ mt: 2 }}>
          <Typography sx={{ fontWeight: 600, mb: 1 }}>ทางแก้ที่ขอไว้แล้ว</Typography>
          {d.activeWorkarounds.map((w) => (
            <Box key={w.taskId} sx={{ display: "flex", alignItems: "center", gap: 1, flexWrap: "wrap", mb: 1 }}>
              <Typography variant="body2">{w.taskName}: {w.workaroundName}</Typography>
              {w.doneOn
                ? <StateLabel state="ready" label={`${w.departmentName} จัดให้แล้ว`} />
                : <Button size="small" disabled={busy} onClick={() => workaround.mutate({ taskId: w.taskId, requested: false })}>ยกเลิก</Button>}
            </Box>
          ))}
        </Box>
      )}
    </Paper>
  );
}

function CauseItem({ cause, busy, onWorkaround, onRemind, newHireName }: {
  cause: Cause; busy: boolean; onWorkaround: () => void; onRemind: (code: string) => void; newHireName: string;
}) {
  return (
    <Box>
      <Typography>{cause.taskName} <Typography component="span" variant="body2" color="text.secondary">กระทบ {cause.affectedSlots} ช่วง</Typography></Typography>
      <Typography variant="body2" color="text.secondary" sx={{ mb: 1 }}>{cause.text}</Typography>
      <Box sx={{ display: "flex", gap: 1, flexWrap: "wrap" }}>
        {cause.workaroundName && <Button variant="contained" size="small" disabled={busy} onClick={onWorkaround}>{cause.workaroundName}</Button>}
        {cause.documentCode && (cause.remindedOn
          ? <Button variant="outlined" size="small" disabled>เตือนแล้ว</Button>
          : <Button variant="outlined" size="small" disabled={busy} onClick={() => onRemind(cause.documentCode!)}>เตือน{newHireName}ส่ง{cause.documentName}</Button>)}
      </Box>
    </Box>
  );
}

/** ลองเลื่อนวันเริ่มงาน: เห็นผลทันทีโดยยังไม่บันทึก มีปุ่มกลับวันเดิม และปุ่มยืนยันถึงจะเลื่อนจริง */
function TrialBox({ d, trial, setTrialDate }: { d: DayOne; trial: TrialState; setTrialDate: (v: string | null) => void }) {
  const client = useQueryClient();
  const [picked, setPicked] = useState("");
  const confirm = useMutation({
    mutationFn: (startDate: string) => api(`/new-hires/${d.newHireId}/start-date`, "PATCH", { startDate }),
    onSuccess: async () => {
      setTrialDate(null);
      setPicked("");
      await client.invalidateQueries();
    },
  });
  const tryDate = (date: string) => setTrialDate(date === d.currentStartDate ? null : date);
  const backToActual = () => { setTrialDate(null); setPicked(""); };
  const earliest = d.earliestClearDate;

  return (
    <Paper variant="outlined" sx={{ p: 2 }}>
      <Typography sx={{ fontWeight: 600, mb: 1 }}>ลองเลื่อนวันเริ่มงาน</Typography>
      <Typography variant="body2" color="text.secondary" sx={{ mb: 1.5 }}>
        {earliest === d.currentStartDate
          ? "วันเริ่มงานตอนนี้ไม่ติดแล้ว"
          : earliest ? `วันเร็วที่สุดที่ไม่ติด ถ้าไม่ใช้ทางแก้เพิ่ม: ${thaiDate(earliest)}` : ""}
      </Typography>
      {earliest && earliest !== d.currentStartDate && (
        <>
          <Button variant={trial.date === earliest ? "contained" : "outlined"} size="small" onClick={() => { setPicked(""); tryDate(earliest); }}>
            วันเร็วที่สุดที่ไม่ติด
          </Button>
          <Typography component="label" htmlFor="trial-date" variant="body2" color="text.secondary" sx={{ display: "block", mt: 1.5, mb: 0.5 }}>
            หรือเลือกวันเอง
          </Typography>
        </>
      )}
      {!(earliest && earliest !== d.currentStartDate) && (
        <Typography component="label" htmlFor="trial-date" variant="body2" color="text.secondary" sx={{ display: "block", mb: 0.5 }}>
          เลือกวันเอง
        </Typography>
      )}
      {/* ช่องวันที่กับปุ่มเป็นชุดเดียวกัน: กรอบเดียว ช่องซ้าย ปุ่มติดขวา สูงเท่ากัน */}
      <Box sx={{ display: "flex", alignItems: "stretch", height: 40, maxWidth: 340 }}>
        <TextField
          id="trial-date"
          type="date"
          size="small"
          value={picked || trial.date || d.currentStartDate}
          onChange={(e) => setPicked(e.target.value)}
          slotProps={{ htmlInput: { min: d.today } }}
          sx={{
            flex: 1,
            "& .MuiOutlinedInput-root": { height: "100%", borderTopRightRadius: 0, borderBottomRightRadius: 0 },
          }}
        />
        <Button
          variant="outlined"
          disabled={!isIsoDate(picked) || picked === (trial.date ?? d.currentStartDate)}
          onClick={() => tryDate(picked)}
          sx={{ ml: "-1px", borderTopLeftRadius: 0, borderBottomLeftRadius: 0, whiteSpace: "nowrap", flexShrink: 0 }}
        >
          ดูผลวันที่เลือก
        </Button>
      </Box>
      {trial.error && (
        <Alert severity="error" sx={{ mt: 2 }}>
          ลอง {thaiDate(trial.date!)} ไม่ได้: {trial.error} หน้านี้ยังแสดงผลของวันเริ่มงานจริง เลือกวันใหม่ได้เลย
        </Alert>
      )}
      {trial.date && (
        <>
        {/* สองปุ่มอยู่ข้างกัน สูงเท่ากัน วันที่เต็มอยู่ในแถบด้านบนของหน้าแล้ว ในปุ่มจึงใช้วันที่แบบสั้น */}
        <Box sx={{ display: "flex", gap: 1, mt: 2, alignItems: "stretch" }}>
          {!trial.error && (
            <Button
              variant="contained"
              disabled={confirm.isPending || !trial.ready}
              onClick={() => confirm.mutate(trial.date!)}
              aria-label={`ยืนยันเลื่อนวันเริ่มงานเป็น ${thaiDate(trial.date)}`}
              sx={{ flex: 1, whiteSpace: "nowrap" }}
            >
              ยืนยันเลื่อนเป็น {shortThaiDate(trial.date)}
            </Button>
          )}
          <Button
            variant="outlined"
            startIcon={<UndoIcon />}
            disabled={confirm.isPending}
            onClick={backToActual}
            aria-label={`กลับวันเดิม ${thaiDate(d.currentStartDate)}`}
            sx={{ flex: trial.error ? "0 0 auto" : 1, whiteSpace: "nowrap", bgcolor: "#ffffff", color: "primary.main", borderColor: "primary.main", fontWeight: 700 }}
          >
            กลับวันเดิม ({shortThaiDate(d.currentStartDate)})
          </Button>
        </Box>
        {trial.loading && <Typography variant="body2" color="text.secondary" role="status" sx={{ mt: 1 }}>กำลังคำนวณผลของวันที่เลือก</Typography>}
        </>
      )}
      {confirm.isError && <Alert severity="error" sx={{ mt: 1 }}>{confirm.error.message}</Alert>}
    </Paper>
  );
}
