"use client";
import { useState } from "react";
import { Alert, Box, Button, Dialog, DialogActions, DialogContent, DialogTitle, TextField, Typography } from "@mui/material";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { api, ApiError } from "@/lib/api-client";
import { thaiDate } from "@/lib/date";
import type { AlertItem } from "./alertsApi";

const MIN = 5, MAX = 300;

/** HR ตอบเรื่อง "ไม่มีคนให้ถาม" พนักงานใหม่เป็นคนอ่านคำตอบนี้ บันทึกไม่ผ่านขึ้นข้อความในหน้าต่างนี้ */
export function ResolveDialog({ alert, onClose }: { alert: AlertItem; onClose: () => void }) {
  const client = useQueryClient();
  const [note, setNote] = useState("");
  const length = note.trim().length;
  const valid = length >= MIN && length <= MAX;
  const save = useMutation({
    mutationFn: () => api(`/alerts/${alert.id}/resolve`, "POST", { note: note.trim() }),
    onSuccess: async () => {
      onClose();
      await client.invalidateQueries();
    },
  });
  const fieldMsg = save.error instanceof ApiError ? save.error.fields?.note?.[0] : undefined;
  const name = alert.newHireName;

  return (
    <Dialog open onClose={save.isPending ? undefined : onClose} fullWidth maxWidth="sm" aria-labelledby="resolve-title">
      <DialogTitle id="resolve-title">{alert.title}</DialogTitle>
      <DialogContent dividers>
        <Typography color="text.secondary" sx={{ fontSize: 13 }}>
          หัวข้อ: {alert.helpTopicTitle ?? "-"} · ส่งเมื่อ {thaiDate(alert.createdOn)}
        </Typography>
        <Box sx={{ my: 1.5, p: 1.5, borderRadius: 1, bgcolor: "action.hover" }}>
          <Typography color="text.secondary" sx={{ fontSize: 13 }}>ข้อความของ{name}</Typography>
          <Typography sx={{ overflowWrap: "anywhere", whiteSpace: "pre-wrap" }}>{alert.privateNote ?? "ไม่ได้เขียนข้อความเพิ่ม"}</Typography>
        </Box>
        <TextField
          label={`ตอบ${name}ว่าอะไร`} value={note} onChange={(e) => setNote(e.target.value)}
          multiline rows={4} fullWidth autoFocus
          error={!!fieldMsg || length > MAX}
          helperText={fieldMsg ?? `บอกว่าจัดการอะไรให้แล้ว หรือให้ติดต่อใคร · ${length}/${MAX} ตัวอักษร`}
        />
        <Typography color="text.secondary" sx={{ fontSize: 13, mt: 1 }}>
          {name}จะเห็นข้อความนี้ในหน้า &quot;เรื่องนี้ถามใคร&quot;
        </Typography>
        {save.isError && !fieldMsg && <Alert severity="error" sx={{ mt: 1.5 }}>{save.error.message}</Alert>}
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose} disabled={save.isPending}>ยกเลิก</Button>
        <Button variant="contained" disabled={!valid || save.isPending} onClick={() => save.mutate()}>
          {save.isPending ? "กำลังส่ง..." : "ส่งคำตอบและปิดเรื่อง"}
        </Button>
      </DialogActions>
    </Dialog>
  );
}
