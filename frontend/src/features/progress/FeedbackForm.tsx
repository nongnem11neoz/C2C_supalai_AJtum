"use client";
import { useEffect, useRef, useState } from "react";
import { Alert, Box, Button, MenuItem, Paper, TextField, Typography } from "@mui/material";
import { api } from "@/lib/api-client";
import { thaiDate } from "@/lib/date";
import { StateLabel } from "@/components/StateLabel";
import { fieldError, periodRange, type Period, type Progress, useSave, type Verdict, verdictState, verdictText } from "./progressApi";

/**
 * ฟอร์มฟีดแบ็กของหัวหน้า ออกแบบให้เสร็จใน 1 นาที: เปิดที่รอบที่ควรให้ก่อนเลย (API บอก feedbackPeriodNo)
 * สิ่งที่พนักงานใหม่เขียนอยู่ข้างฟอร์ม กดปุ่มใหญ่ 1 ปุ่ม พิมพ์ข้อความ แล้วส่ง
 */
export function FeedbackForm({ progress }: { progress: Progress }) {
  // รอบที่ให้ได้: เริ่มแล้ว และยังไม่มีฟีดแบ็ก หรือมีแต่พนักงานใหม่ยังไม่อ่าน (แก้ได้)
  const choices = progress.periods.filter((p) => p.hasStarted && !p.feedback?.readOn);
  const [chosenNo, setChosenNo] = useState<number | null>(null);
  // เก็บผลที่ส่งล่าสุดไว้ที่นี่ เพราะส่งแล้วฟอร์มเลื่อนไปรอบถัดไปที่ยังค้าง ข้อความยืนยันจะได้ไม่หายไปกับฟอร์มเดิม
  const [saved, setSaved] = useState<{ no: number; verdict: Verdict } | null>(null);
  const period = choices.find((p) => p.no === (chosenNo ?? progress.feedbackPeriodNo)) ?? choices.at(-1);
  const name = progress.newHireName;
  const box = useRef<HTMLElement>(null);

  // มาจากปุ่ม "ให้ฟีดแบ็ก" หน้า /manager (#feedback) เลื่อนมาที่ฟอร์มเอง เพราะตอนเปลี่ยนหน้าข้อมูลยังโหลดไม่เสร็จ
  useEffect(() => {
    if (window.location.hash === "#feedback") box.current?.scrollIntoView({ block: "start" });
  }, []);

  return (
    <Paper ref={box} variant="outlined" component="section" id="feedback" sx={{ p: 2, my: 2, borderColor: "primary.main", scrollMarginTop: 80 }}>
      <Typography variant="h6" component="h2">ให้ฟีดแบ็ก{name}</Typography>
      {saved && (
        <Alert severity="success" sx={{ mt: 1.5 }}>
          ส่งฟีดแบ็กรอบ {saved.no} ให้{name}แล้ว · <StateLabel state={verdictState(saved.verdict)} label={verdictText[saved.verdict]} />
        </Alert>
      )}
      {!period ? (
        <Typography color="text.secondary" sx={{ mt: 1 }}>
          {progress.periods[0].hasStarted
            ? `ให้ฟีดแบ็กครบทุกรอบที่เริ่มแล้ว และ${name}อ่านแล้ว`
            : `ให้ฟีดแบ็กได้ตั้งแต่วันแรกของรอบ 1 (${thaiDate(progress.periods[0].startsOn)})`}
        </Typography>
      ) : (
        <>
          {choices.length > 1 && (
            <TextField
              // ไม่กว้างเกินจอ ชื่อรอบยาวตัดด้วย ... ในช่อง และขึ้นบรรทัดใหม่ในรายการ (decisions Phase 10 ข้อ 3)
              select size="small" label="รอบที่ให้ฟีดแบ็ก" value={period.no} sx={{ mt: 1.5, minWidth: 280, maxWidth: "100%" }}
              onChange={(e) => setChosenNo(Number(e.target.value))}
              slotProps={{ select: { MenuProps: { slotProps: { paper: { sx: { maxWidth: "calc(100vw - 32px)" } } } } } }}
            >
              {choices.map((p) => (
                <MenuItem key={p.id} value={p.no} sx={{ whiteSpace: "normal" }}>
                  รอบ {p.no} ({periodRange(p)}){p.isOverdue ? " เลยกำหนด" : ""}{p.feedback ? " ให้แล้ว ยังไม่อ่าน" : ""}
                </MenuItem>
              ))}
            </TextField>
          )}
          <Box sx={{ display: "grid", gridTemplateColumns: { xs: "1fr", md: "1fr 1fr" }, gap: 2, mt: 2 }}>
            <WhatTheyWrote period={period} name={name} />
            {/* key ตามรอบ เปลี่ยนรอบแล้วฟอร์มเริ่มใหม่จากข้อมูลของรอบนั้น */}
            <FeedbackFields key={period.id} period={period} name={name} onSaved={(v) => { setChosenNo(null); setSaved({ no: period.no, verdict: v }); }} />
          </Box>
        </>
      )}
    </Paper>
  );
}

/** สิ่งที่พนักงานใหม่เขียนในรอบนั้น หัวหน้าจะได้อ่านก่อนให้ฟีดแบ็กโดยไม่ต้องเลื่อนหา */
function WhatTheyWrote({ period, name }: { period: Period; name: string }) {
  return (
    <Box>
      <Typography sx={{ fontWeight: 600 }}>รอบ {period.no} · {periodRange(period)}</Typography>
      <Typography sx={{ fontSize: 13, mt: 1, color: "text.secondary" }}>เป้าหมาย</Typography>
      {period.goals.length === 0 ? (
        <Typography color="text.secondary">ไม่มีเป้าหมาย</Typography>
      ) : (
        period.goals.map((g) => <Typography key={g.id}>{g.done ? "เสร็จแล้ว" : "ยังไม่เสร็จ"} · {g.title}</Typography>)
      )}
      <Typography sx={{ fontSize: 13, mt: 1.5, color: "text.secondary" }}>{name}เขียนว่าทำอะไรเสร็จ</Typography>
      <Typography>{period.update?.finished ?? `${name}ยังไม่ได้เขียน`}</Typography>
      <Typography sx={{ fontSize: 13, mt: 1.5, color: "text.secondary" }}>ติดเรื่องอะไร</Typography>
      <Typography>{period.update ? period.update.stuckWith ?? "ไม่ได้บอกว่าติดอะไร" : "-"}</Typography>
    </Box>
  );
}

function FeedbackFields({ period, name, onSaved }: { period: Period; name: string; onSaved: (v: Verdict) => void }) {
  const [verdict, setVerdict] = useState<Verdict | null>(period.feedback?.verdict ?? null);
  const [message, setMessage] = useState(period.feedback?.message ?? "");
  const [nextStep, setNextStep] = useState(period.feedback?.nextStep ?? "");
  const [tried, setTried] = useState(false);
  const save = useSave(
    (v: Verdict) => api(`/periods/${period.id}/feedback`, "PUT", { verdict: v, message, nextStep: v === "adjust" ? nextStep : null }),
    () => verdict && onSaved(verdict),
  );

  // ตรวจในหน้าเว็บก่อนส่ง จะได้บอกทันทีว่าขาดช่องไหน API ก็ตรวจซ้ำอีกที
  const missing = [
    !verdict && "เลือก \"ไปได้ดี\" หรือ \"ควรปรับ\"",
    message.trim().length < 10 && "ข้อความถึงพนักงานใหม่ (อย่างน้อย 10 ตัวอักษร)",
    verdict === "adjust" && nextStep.trim().length < 10 && "ขั้นต่อไป (อย่างน้อย 10 ตัวอักษร)",
  ].filter(Boolean) as string[];
  const submit = () => {
    setTried(true);
    if (missing.length === 0 && verdict) save.mutate(verdict);
  };

  return (
    <Box>
      {period.feedback && (
        <Alert severity="info" sx={{ mb: 1.5 }}>
          ให้ฟีดแบ็กรอบนี้แล้วเมื่อ {thaiDate(period.feedback.givenOn)} {name}ยังไม่ได้อ่าน แก้ได้
        </Alert>
      )}
      <Box role="group" aria-label="รอบนี้เป็นยังไง" sx={{ display: "flex", gap: 1 }}>
        {(["on_track", "adjust"] as const).map((v) => (
          <Button
            key={v}
            size="large"
            variant={verdict === v ? "contained" : "outlined"}
            aria-pressed={verdict === v}
            onClick={() => setVerdict(v)}
            sx={{ flex: 1, py: 1.5, fontSize: 17 }}
          >
            {verdictText[v]}
          </Button>
        ))}
      </Box>
      <TextField
        fullWidth multiline rows={3} label={`ข้อความถึง${name}`} value={message} sx={{ mt: 2 }}
        onChange={(e) => setMessage(e.target.value)}
        slotProps={{ htmlInput: { maxLength: 500 } }}
        error={(tried && message.trim().length < 10) || !!fieldError(save.error, "message")}
        helperText={fieldError(save.error, "message") ?? "10–500 ตัวอักษร"}
      />
      {verdict === "adjust" && (
        <TextField
          fullWidth multiline rows={2} label="ขั้นต่อไป ต้องทำอะไร" value={nextStep} sx={{ mt: 2 }}
          onChange={(e) => setNextStep(e.target.value)}
          slotProps={{ htmlInput: { maxLength: 300 } }}
          error={(tried && nextStep.trim().length < 10) || !!fieldError(save.error, "nextStep")}
          helperText={fieldError(save.error, "nextStep") ?? "บอกให้ชัดว่าต้องทำอะไร 10–300 ตัวอักษร"}
        />
      )}
      {tried && missing.length > 0 && (
        <Alert severity="warning" sx={{ mt: 1.5 }}>ยังส่งไม่ได้ ขาด: {missing.join(", ")}</Alert>
      )}
      {save.isError && <Alert severity="error" sx={{ mt: 1.5 }}>{save.error.message}</Alert>}
      <Button variant="contained" size="large" sx={{ mt: 2 }} disabled={save.isPending} onClick={submit}>
        {save.isPending ? "กำลังส่ง..." : period.feedback ? `บันทึกฟีดแบ็กรอบ ${period.no} ที่แก้` : `ส่งฟีดแบ็กรอบ ${period.no} ให้${name}`}
      </Button>
      <Typography color="text.secondary" sx={{ fontSize: 13, mt: 1 }}>{name}และ HR เห็นฟีดแบ็กนี้ แก้ได้จนกว่า{name}จะเปิดอ่าน</Typography>
    </Box>
  );
}
