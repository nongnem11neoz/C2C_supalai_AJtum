"use client";
import { forwardRef, useState } from "react";
import { Alert, Box, Button, MenuItem, Paper, TextField, Typography } from "@mui/material";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { api, ApiError } from "@/lib/api-client";
import type { HelpTopic } from "./peopleApi";

const NOTE_MAX = 300;

/**
 * กล่องเดียว "ถามแล้วไม่ได้คำตอบ หรือไม่รู้จะถามใคร?" แทนปุ่มที่เคยซ้ำทุกหัวข้อ
 * open กับ topicId อยู่ที่หน้าแม่ เพราะการ์ดหัวข้อ Buddy เปิดฟอร์มนี้โดยเลือกหัวข้อให้แล้วได้
 */
export const HelpBox = forwardRef<HTMLDivElement, {
  topics: HelpTopic[]; open: boolean; topicId: string; sent: string | null;
  onOpen: () => void; onTopic: (id: string) => void; onClose: () => void; onSent: (title: string) => void;
}>(function HelpBox({ topics, open, topicId, sent, onOpen, onTopic, onClose, onSent }, ref) {
  return (
    <Paper ref={ref} variant="outlined" sx={{ p: 2, mb: 2, borderColor: "primary.main", scrollMarginTop: 80 }}>
      <Typography sx={{ fontWeight: 600 }}>ถามแล้วไม่ได้คำตอบ หรือไม่รู้จะถามใคร?</Typography>
      <Typography color="text.secondary" sx={{ fontSize: 14, mb: 1 }}>บอก HR ได้ HR จะช่วยหาคนตอบให้</Typography>
      {sent && !open && (
        <Alert severity="success" sx={{ mb: 1 }}>ส่งเรื่อง &quot;{sent}&quot; ให้ HR แล้ว รอคำตอบในการ์ดของหัวข้อนั้น</Alert>
      )}
      {open
        ? <AskForm topics={topics} topicId={topicId} onTopic={onTopic} onClose={onClose} onSent={onSent} />
        : <Button variant="outlined" onClick={onOpen}>ให้ HR ช่วย</Button>}
    </Paper>
  );
});

/** ฟอร์มส่งถึง HR ส่งไม่ผ่านขึ้นข้อความในฟอร์มนี้ หน้าไม่เปลี่ยน */
function AskForm({ topics, topicId, onTopic, onClose, onSent }: {
  topics: HelpTopic[]; topicId: string; onTopic: (id: string) => void; onClose: () => void; onSent: (title: string) => void;
}) {
  const client = useQueryClient();
  const [note, setNote] = useState("");
  const topic = topics.find((t) => t.id === topicId && !t.pending);
  const tooLong = note.trim().length > NOTE_MAX;
  const send = useMutation({
    mutationFn: () => api("/me/no-one-to-ask", "POST", { helpTopicId: topicId, note: note.trim() || null }),
    onSuccess: async () => {
      onSent(topic?.title ?? "");
      await client.invalidateQueries();
    },
  });
  const fieldMsg = send.error instanceof ApiError ? send.error.fields?.note?.[0] ?? send.error.fields?.helpTopicId?.[0] : undefined;

  return (
    <Box component="form" onSubmit={(e) => { e.preventDefault(); if (topic && !tooLong) send.mutate(); }} sx={{ display: "grid", gap: 1.5 }}>
      <TextField
        select label="เรื่องที่อยากให้ HR ช่วย" value={topic ? topicId : ""} onChange={(e) => onTopic(e.target.value)}
        size="small" fullWidth
        slotProps={{ select: { MenuProps: { slotProps: { paper: { sx: { maxWidth: "calc(100vw - 32px)" } } } } } }}
      >
        {topics.map((t) => (
          <MenuItem key={t.id} value={t.id} disabled={!!t.pending} sx={{ whiteSpace: "normal" }}>
            {t.title}{t.pending ? " (รอคำตอบอยู่)" : ""}
          </MenuItem>
        ))}
      </TextField>
      <TextField
        label="เล่าเพิ่มให้ HR (ไม่บังคับ)" value={note} onChange={(e) => setNote(e.target.value)}
        multiline rows={3} fullWidth size="small"
        error={tooLong || !!fieldMsg}
        helperText={fieldMsg ?? `${note.trim().length}/${NOTE_MAX} ตัวอักษร`}
      />
      <Typography color="text.secondary" sx={{ fontSize: 13 }}>
        HR เห็นข้อความนี้คนเดียว หัวหน้าไม่เห็น และไม่ใช้ประเมินทดลองงาน
      </Typography>
      {send.isError && !fieldMsg && <Alert severity="error">{send.error.message}</Alert>}
      <Box sx={{ display: "flex", gap: 1, flexWrap: "wrap" }}>
        <Button type="submit" variant="contained" disabled={!topic || tooLong || send.isPending}>
          {send.isPending ? "กำลังส่ง..." : "ส่งให้ HR"}
        </Button>
        <Button onClick={onClose} disabled={send.isPending}>ยกเลิก</Button>
      </Box>
    </Box>
  );
}
