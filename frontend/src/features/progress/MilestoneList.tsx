"use client";
import { useState } from "react";
import { Alert, Box, Button, Paper, TextField, Typography } from "@mui/material";
import { api } from "@/lib/api-client";
import { thaiDate } from "@/lib/date";
import { fieldError, type Milestone, milestoneText, useSave } from "./progressApi";

/**
 * นัดสำคัญ 3 นัด editable คือหัวหน้ากดบันทึกว่าคุยแล้วได้ (ตั้งแต่ 7 วันก่อนวันนัด)
 * นัดสุดท้ายเป็นแค่การบันทึกว่าคุยแล้ว ไม่มีช่องเลือกผลทดลองงาน
 */
export function MilestoneList({ milestones, today, editable, name }: { milestones: Milestone[]; today: string; editable: boolean; name: string }) {
  return (
    <Box>
      {milestones.map((m) => (
        <MilestoneRow key={m.id} milestone={m} canEdit={editable && today >= m.opensOn} editable={editable} name={name} />
      ))}
    </Box>
  );
}

function MilestoneRow({ milestone: m, canEdit, editable, name }: { milestone: Milestone; canEdit: boolean; editable: boolean; name: string }) {
  const [open, setOpen] = useState(false);
  return (
    <Box sx={{ py: 1.5, borderBottom: 1, borderColor: "divider" }}>
      <Box sx={{ display: "flex", justifyContent: "space-between", gap: 1, flexWrap: "wrap", alignItems: "center" }}>
        <Typography sx={{ fontWeight: 500 }}>
          {milestoneText[m.kind]} · {thaiDate(m.dueOn)}{" "}
          <Typography component="span" color="text.secondary" sx={{ fontSize: 13 }}>
            {m.heldOn ? `คุยแล้ว ${thaiDate(m.heldOn)}` : "ยังไม่ได้คุย"}
          </Typography>
        </Typography>
        {canEdit && !open && (
          <Button size="small" variant={m.heldOn ? "text" : "outlined"} onClick={() => setOpen(true)}>
            {m.heldOn ? "แก้บันทึก" : "บันทึกว่าคุยแล้ว"}
          </Button>
        )}
        {editable && !canEdit && (
          <Typography color="text.secondary" sx={{ fontSize: 13 }}>บันทึกได้ตั้งแต่ {thaiDate(m.opensOn)}</Typography>
        )}
      </Box>
      {m.summary && !open && <Typography sx={{ mt: 0.5 }}>คุยเรื่อง: {m.summary}</Typography>}
      {m.missing && !open && <Typography sx={{ mt: 0.5 }}>ยังขาด: {m.missing}</Typography>}
      {open && <MilestoneForm milestone={m} name={name} onDone={() => setOpen(false)} />}
    </Box>
  );
}

function MilestoneForm({ milestone: m, name, onDone }: { milestone: Milestone; name: string; onDone: () => void }) {
  const [summary, setSummary] = useState(m.summary ?? "");
  const [missing, setMissing] = useState(m.missing ?? "");
  const [tried, setTried] = useState(false);
  const save = useSave(() => api(`/milestones/${m.id}`, "PUT", { summary, missing }), onDone);
  const needsMissing = m.kind === "day_90";
  const lacks = [
    summary.trim().length < 10 && "คุยเรื่องอะไร (อย่างน้อย 10 ตัวอักษร)",
    needsMissing && missing.trim().length < 10 && "ยังขาดอะไร (นัดวันที่ 90 ต้องกรอก อย่างน้อย 10 ตัวอักษร)",
  ].filter(Boolean) as string[];

  return (
    <Paper variant="outlined" sx={{ p: 2, mt: 1, borderColor: "primary.main" }}>
      <TextField
        fullWidth multiline rows={2} label="คุยเรื่องอะไร" value={summary}
        onChange={(e) => setSummary(e.target.value)}
        slotProps={{ htmlInput: { maxLength: 500 } }}
        error={(tried && summary.trim().length < 10) || !!fieldError(save.error, "summary")}
        helperText={fieldError(save.error, "summary") ?? "10–500 ตัวอักษร"}
      />
      <TextField
        fullWidth multiline rows={2} sx={{ mt: 1.5 }}
        label={needsMissing ? "ยังขาดอะไร (ต้องกรอก)" : "ยังขาดอะไร (ไม่บังคับ)"} value={missing}
        onChange={(e) => setMissing(e.target.value)}
        slotProps={{ htmlInput: { maxLength: 500 } }}
        error={(tried && needsMissing && missing.trim().length < 10) || !!fieldError(save.error, "missing")}
        helperText={fieldError(save.error, "missing") ?? (needsMissing ? `บอก${name}ตอนนี้ จะได้มีเวลาแก้ก่อนครบ 119 วัน` : "ไม่เกิน 500 ตัวอักษร")}
      />
      {tried && lacks.length > 0 && <Alert severity="warning" sx={{ mt: 1.5 }}>ยังบันทึกไม่ได้ ขาด: {lacks.join(", ")}</Alert>}
      {save.isError && <Alert severity="error" sx={{ mt: 1.5 }}>{save.error.message}</Alert>}
      <Box sx={{ display: "flex", gap: 1, mt: 1.5 }}>
        <Button variant="contained" disabled={save.isPending} onClick={() => { setTried(true); if (lacks.length === 0) save.mutate(undefined); }}>
          {save.isPending ? "กำลังบันทึก..." : `บันทึก${milestoneText[m.kind]}`}
        </Button>
        <Button variant="outlined" disabled={save.isPending} onClick={onDone}>ยกเลิก</Button>
      </Box>
      <Typography color="text.secondary" sx={{ fontSize: 13, mt: 1 }}>{name}และ HR เห็นบันทึกนี้</Typography>
    </Paper>
  );
}
