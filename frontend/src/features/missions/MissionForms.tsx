"use client";
import { useState, type ReactNode } from "react";
import { Alert, Box, Button, FormControl, FormControlLabel, FormHelperText, FormLabel, Radio, RadioGroup, TextField, Typography } from "@mui/material";
import { ApiError } from "@/lib/api-client";
import { ASK_NOTE, feelings, itemNames, itemStates, useSubmitMission, whoSees, type ItemCode } from "./missionsApi";

type FormProps = { code: string; onDone: (title: string) => void };

/**
 * ฟอร์มของแต่ละภารกิจ เก็บข้อความไว้ใน state ของฟอร์มเอง หน้า MissionsPage ไม่ถอดฟอร์มออกตอนพับ
 * ข้อความที่พิมพ์ค้างจึงไม่หายเมื่อสลับไปเปิดอันอื่น และไม่หายเมื่อส่งไม่ผ่าน
 */
export function MissionForm({ code, onDone }: FormProps) {
  switch (code) {
    case "hello": return <HelloForm code={code} onDone={onDone} />;
    case "day1_report": return <Day1Form code={code} onDone={onDone} />;
    case "ask_manager": return <AskForm code={code} onDone={onDone} />;
    default: return <MeetForm code={code} onDone={onDone} />;
  }
}

/** error ของช่องนั้นจาก API (ตัดช่องว่างและตรวจความยาวที่ API) */
function useFieldError(error: Error | null) {
  return (field: string) => (error instanceof ApiError ? error.fields?.[field]?.[0] : undefined);
}

/** ท้ายฟอร์ม: ใครเห็น ส่งแล้วแก้ไม่ได้ ปุ่มส่ง และข้อความเมื่อส่งไม่ผ่านที่ไม่ใช่ของช่องใดช่องหนึ่ง */
function Footer({ code, pending, error, children }: { code: string; pending: boolean; error: Error | null; children?: ReactNode }) {
  const fieldErrors = error instanceof ApiError && error.fields && Object.keys(error.fields).length > 0;
  return (
    <Box sx={{ mt: 2 }}>
      {children}
      <Typography color="text.secondary" sx={{ fontSize: 13 }}>{whoSees[code]} · ส่งแล้วแก้ไม่ได้</Typography>
      {error && (
        <Alert severity="error" sx={{ mt: 1 }}>
          {fieldErrors ? "ยังส่งไม่ได้ ดูช่องที่มีข้อความสีแดง" : error.message}
        </Alert>
      )}
      <Button type="submit" variant="contained" disabled={pending} sx={{ mt: 1 }}>
        {pending ? "กำลังส่ง..." : "ส่ง"}
      </Button>
    </Box>
  );
}

const count = (s: string, max: number) => `${s.trim().length}/${max} ตัวอักษร`;

function HelloForm({ code, onDone }: FormProps) {
  const [nickname, setNickname] = useState("");
  const [intro, setIntro] = useState("");
  const send = useSubmitMission(code, onDone);
  const err = useFieldError(send.error);
  return (
    <Box component="form" noValidate onSubmit={(e) => { e.preventDefault(); send.mutate({ nickname, intro }); }} sx={{ display: "grid", gap: 2 }}>
      <TextField
        label="ชื่อเล่น (ไม่บังคับ)" value={nickname} onChange={(e) => setNickname(e.target.value)} size="small"
        error={!!err("nickname")} helperText={err("nickname") ?? "ชื่อที่อยากให้ทีมเรียก กรอกแล้วจะใช้แทนชื่อจริงทุกหน้า"}
        slotProps={{ htmlInput: { maxLength: 40 } }}
      />
      <TextField
        label="แนะนำตัว" value={intro} onChange={(e) => setIntro(e.target.value)} multiline rows={4} fullWidth
        error={!!err("intro")} helperText={err("intro") ?? `เช่น ชอบทำอะไร ถนัดเรื่องไหน · ${count(intro, 300)} (อย่างน้อย 10)`}
      />
      <Footer code={code} pending={send.isPending} error={send.error} />
    </Box>
  );
}

function Day1Form({ code, onDone }: FormProps) {
  const [items, setItems] = useState<Partial<Record<ItemCode, string>>>({});
  const [feeling, setFeeling] = useState("");
  const [note, setNote] = useState("");
  const send = useSubmitMission(code, onDone);
  const err = useFieldError(send.error);
  return (
    <Box
      component="form" noValidate
      onSubmit={(e) => { e.preventDefault(); send.mutate({ items, feeling: feeling ? Number(feeling) : null, note }); }}
      sx={{ display: "grid", gap: 2 }}
    >
      <Typography>วันแรกได้ของเหล่านี้แล้วหรือยัง</Typography>
      {(Object.keys(itemNames) as ItemCode[]).map((c) => (
        <FormControl key={c} error={!!err(`items.${c}`)}>
          <FormLabel id={`item-${c}`} sx={{ color: "text.primary", fontWeight: 500 }}>{itemNames[c]}</FormLabel>
          <RadioGroup row aria-labelledby={`item-${c}`} value={items[c] ?? ""} onChange={(e) => setItems((s) => ({ ...s, [c]: e.target.value }))}>
            {Object.entries(itemStates).map(([v, label]) => <FormControlLabel key={v} value={v} control={<Radio size="small" />} label={label} />)}
          </RadioGroup>
          {err(`items.${c}`) && <FormHelperText>{err(`items.${c}`)}</FormHelperText>}
        </FormControl>
      ))}
      <FormControl error={!!err("feeling")}>
        <FormLabel id="feeling" sx={{ color: "text.primary", fontWeight: 500 }}>วันแรกรู้สึกยังไง</FormLabel>
        <RadioGroup row aria-labelledby="feeling" value={feeling} onChange={(e) => setFeeling(e.target.value)}>
          {feelings.map((label, i) => <FormControlLabel key={label} value={String(i + 1)} control={<Radio size="small" />} label={label} />)}
        </RadioGroup>
        {err("feeling") && <FormHelperText>{err("feeling")}</FormHelperText>}
      </FormControl>
      <TextField
        label="เล่าเพิ่ม (ไม่บังคับ)" value={note} onChange={(e) => setNote(e.target.value)} multiline rows={3} fullWidth
        error={!!err("note")} helperText={err("note") ?? count(note, 300)}
      />
      <Footer code={code} pending={send.isPending} error={send.error} />
    </Box>
  );
}

function AskForm({ code, onDone }: FormProps) {
  const [questions, setQuestions] = useState(["", "", ""]);
  const send = useSubmitMission(code, onDone);
  const err = useFieldError(send.error);
  return (
    <Box component="form" noValidate onSubmit={(e) => { e.preventDefault(); send.mutate({ questions }); }} sx={{ display: "grid", gap: 2 }}>
      <Typography>{ASK_NOTE}</Typography>
      {questions.map((q, i) => (
        <TextField
          key={i} label={`คำถามข้อ ${i + 1}`} value={q} fullWidth multiline rows={2}
          onChange={(e) => setQuestions((s) => s.map((x, j) => (j === i ? e.target.value : x)))}
          error={!!err(`questions[${i}]`)} helperText={err(`questions[${i}]`) ?? count(q, 200)}
        />
      ))}
      <Footer code={code} pending={send.isPending} error={send.error} />
    </Box>
  );
}

function MeetForm({ code, onDone }: FormProps) {
  const [people, setPeople] = useState([0, 1, 2].map(() => ({ name: "", topic: "" })));
  const send = useSubmitMission(code, onDone);
  const err = useFieldError(send.error);
  const set = (i: number, key: "name" | "topic", value: string) =>
    setPeople((s) => s.map((p, j) => (j === i ? { ...p, [key]: value } : p)));
  return (
    <Box component="form" noValidate onSubmit={(e) => { e.preventDefault(); send.mutate({ people }); }} sx={{ display: "grid", gap: 2 }}>
      <Typography>คนในทีมที่ได้คุยแล้ว 3 คน และถามเขาเรื่องอะไรได้ ชื่อจะขึ้นในหน้า &quot;เรื่องนี้ถามใคร&quot;</Typography>
      {people.map((p, i) => (
        <Box key={i} sx={{ display: "grid", gap: 1, gridTemplateColumns: { xs: "1fr", sm: "1fr 2fr" } }}>
          <TextField
            label={`คนที่ ${i + 1}: ชื่อ`} value={p.name} size="small" onChange={(e) => set(i, "name", e.target.value)}
            error={!!err(`people[${i}].name`)} helperText={err(`people[${i}].name`)}
          />
          <TextField
            label="ถามเรื่องอะไรได้" value={p.topic} size="small" onChange={(e) => set(i, "topic", e.target.value)}
            error={!!err(`people[${i}].topic`)} helperText={err(`people[${i}].topic`) ?? count(p.topic, 100)}
          />
        </Box>
      ))}
      <Footer code={code} pending={send.isPending} error={send.error} />
    </Box>
  );
}
