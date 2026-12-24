"use client";
import { useState } from "react";
import { Alert, Box, Button, Checkbox, FormControlLabel, Paper, TextField, Typography } from "@mui/material";
import { useQuery } from "@tanstack/react-query";
import { api } from "@/lib/api-client";
import type { components } from "@/lib/api-types";
import { fieldError, type Goal, type Period, useSave } from "./progressApi";

type Suggestion = components["schemas"]["GoalSuggestionView"];
type Draft = { title: string; doneWhen: string; isFirstTask: boolean };
const empty: Draft = { title: "", doneWhen: "", isFirstTask: false };

/**
 * เป้าหมายของ 1 รอบ editable คือหัวหน้า (เพิ่ม แก้ ลบ ได้เมื่อ API บอก canEditGoals)
 * canTick คือติ๊กเสร็จได้ ใช้ทั้งหัวหน้าและพนักงานใหม่
 */
export function GoalList({ period, position, editable, canTick }: { period: Period; position?: string; editable: boolean; canTick: boolean }) {
  const [editing, setEditing] = useState<string | null>(null);
  const canEdit = editable && period.canEditGoals;
  const tick = useSave((g: { id: string; done: boolean }) => api(`/goals/${g.id}/done`, "PUT", { done: g.done }));
  const remove = useSave((id: string) => api(`/goals/${id}`, "DELETE"));

  return (
    <Box>
      {period.goals.length === 0 && <Typography color="text.secondary">ยังไม่มีเป้าหมายของรอบ {period.no}</Typography>}
      {period.goals.map((g) =>
        editing === g.id ? (
          <GoalForm key={g.id} period={period} goal={g} onDone={() => setEditing(null)} />
        ) : (
          <Box key={g.id} sx={{ display: "flex", alignItems: "flex-start", gap: 1, py: 1, borderBottom: 1, borderColor: "divider" }}>
            <Checkbox
              checked={g.done}
              disabled={!canTick || tick.isPending}
              onChange={(e) => tick.mutate({ id: g.id, done: e.target.checked })}
              slotProps={{ input: { "aria-label": `ทำเสร็จแล้ว: ${g.title}` } }}
              sx={{ mt: -0.5 }}
            />
            <Box sx={{ flex: 1, minWidth: 0 }}>
              <Typography sx={{ fontWeight: 500 }}>
                {g.title} {g.done && <Typography component="span" color="success.main" sx={{ fontSize: 13 }}>(เสร็จแล้ว)</Typography>}
              </Typography>
              <Typography color="text.secondary" sx={{ fontSize: 13 }}>รู้ได้ยังไงว่าเสร็จ: {g.doneWhen}</Typography>
              {g.isFirstTask && <Typography sx={{ fontSize: 13, color: "primary.main" }}>งานชิ้นแรกของวันแรก</Typography>}
            </Box>
            {canEdit && (
              <Box sx={{ display: "flex", gap: 0.5 }}>
                <Button size="small" onClick={() => setEditing(g.id)}>แก้</Button>
                <Button size="small" color="error" disabled={remove.isPending} onClick={() => remove.mutate(g.id)}>ลบ</Button>
              </Box>
            )}
          </Box>
        ),
      )}
      {(tick.isError || remove.isError) && <Alert severity="error" sx={{ mt: 1 }}>{(tick.error ?? remove.error)?.message}</Alert>}
      {canEdit && period.goals.length < 3 && editing === null && <AddGoal period={period} position={position} />}
      {canEdit && period.goals.length >= 3 && (
        <Typography color="text.secondary" sx={{ fontSize: 13, mt: 1 }}>ใส่ครบ 3 ข้อแล้ว ลบข้อเดิมก่อนถ้าจะเพิ่ม</Typography>
      )}
      {editable && !period.canEditGoals && (
        <Typography color="text.secondary" sx={{ fontSize: 13, mt: 1 }}>
          {period.feedback ? "ให้ฟีดแบ็กรอบนี้แล้ว แก้เป้าหมายไม่ได้" : "แก้เป้าหมายได้เฉพาะรอบปัจจุบันและรอบถัดไป"}
        </Typography>
      )}
    </Box>
  );
}

/** ปุ่มเพิ่มเป้าหมาย และตัวอย่างที่กดแล้วกรอกให้เลย จะได้ตั้งเป้าหมายเสร็จเร็ว */
function AddGoal({ period, position }: { period: Period; position?: string }) {
  const [open, setOpen] = useState(false);
  const [draft, setDraft] = useState<Draft>(empty);
  const suggestions = useQuery({
    queryKey: ["goal-suggestions", position, period.no],
    queryFn: () => api<Suggestion[]>(`/goal-suggestions?position=${encodeURIComponent(position ?? "")}&periodNo=${period.no}`),
    enabled: !!position,
  });
  const used = new Set(period.goals.map((g) => g.title));
  const unused = suggestions.data?.filter((s) => !used.has(s.title)) ?? [];

  if (!open)
    return (
      <Box sx={{ display: "flex", gap: 1, flexWrap: "wrap", mt: 1.5 }}>
        <Button variant="outlined" onClick={() => { setDraft(empty); setOpen(true); }}>เพิ่มเป้าหมายรอบ {period.no}</Button>
        {unused.map((s) => (
          <Button
            key={s.id}
            variant="text"
            onClick={() => { setDraft({ title: s.title, doneWhen: s.doneWhen, isFirstTask: period.no === 1 }); setOpen(true); }}
          >
            ใช้ตัวอย่าง: {s.title}
          </Button>
        ))}
      </Box>
    );
  return <GoalForm period={period} initial={draft} onDone={() => setOpen(false)} />;
}

/** ฟอร์มเพิ่มหรือแก้เป้าหมาย ปุ่มบันทึกกับปุ่มยกเลิกอยู่ในกรอบเดียวกับช่องกรอก */
function GoalForm({ period, goal, initial, onDone }: { period: Period; goal?: Goal; initial?: Draft; onDone: () => void }) {
  const [draft, setDraft] = useState<Draft>(goal ? { title: goal.title, doneWhen: goal.doneWhen, isFirstTask: goal.isFirstTask } : initial ?? empty);
  const save = useSave(
    (d: Draft) => (goal ? api(`/goals/${goal.id}`, "PUT", d) : api(`/periods/${period.id}/goals`, "POST", d)),
    onDone,
  );
  const tooShort = draft.title.trim().length < 5 || draft.doneWhen.trim().length < 5;

  return (
    <Paper variant="outlined" sx={{ p: 2, mt: 1.5, borderColor: "primary.main" }}>
      <Typography sx={{ fontWeight: 600, mb: 1 }}>{goal ? "แก้เป้าหมาย" : `เป้าหมายใหม่ของรอบ ${period.no}`}</Typography>
      <TextField
        fullWidth size="small" label="เป้าหมาย" value={draft.title} sx={{ mb: 1.5 }}
        onChange={(e) => setDraft({ ...draft, title: e.target.value })}
        slotProps={{ htmlInput: { maxLength: 120 } }}
        error={!!fieldError(save.error, "title")}
        helperText={fieldError(save.error, "title") ?? "5–120 ตัวอักษร"}
      />
      <TextField
        fullWidth size="small" label="รู้ได้ยังไงว่าเสร็จ" value={draft.doneWhen}
        onChange={(e) => setDraft({ ...draft, doneWhen: e.target.value })}
        slotProps={{ htmlInput: { maxLength: 200 } }}
        error={!!fieldError(save.error, "doneWhen")}
        helperText={fieldError(save.error, "doneWhen") ?? "5–200 ตัวอักษร"}
      />
      {period.no === 1 && (
        <FormControlLabel
          sx={{ mt: 1 }}
          control={<Checkbox checked={draft.isFirstTask} onChange={(e) => setDraft({ ...draft, isFirstTask: e.target.checked })} />}
          label="ใช้เป็นงานชิ้นแรกของวันแรก"
        />
      )}
      {save.isError && !fieldError(save.error, "title") && !fieldError(save.error, "doneWhen") && (
        <Alert severity="error" sx={{ mt: 1 }}>{save.error.message}</Alert>
      )}
      <Box sx={{ display: "flex", gap: 1, mt: 1.5 }}>
        <Button variant="contained" disabled={tooShort || save.isPending} onClick={() => save.mutate(draft)}>
          {save.isPending ? "กำลังบันทึก..." : "บันทึกเป้าหมาย"}
        </Button>
        <Button variant="outlined" disabled={save.isPending} onClick={onDone}>ยกเลิก</Button>
      </Box>
    </Paper>
  );
}
