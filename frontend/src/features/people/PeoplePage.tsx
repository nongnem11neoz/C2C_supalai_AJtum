"use client";
import { useState } from "react";
import { Alert, Box, Button, Link as MuiLink, Paper, TextField, Typography } from "@mui/material";
import Link from "next/link";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { api, ApiError } from "@/lib/api-client";
import { thaiDate } from "@/lib/date";
import { LoadingState } from "@/components/LoadingState";
import { ErrorState } from "@/components/ErrorState";
import { StateLabel } from "@/components/StateLabel";
import { usePeople, type HelpTopic } from "./peopleApi";
import { PersonLine } from "./PeopleCard";

const NOTE_MAX = 300;

/** หน้า /me/people: คนของคุณ เรื่องนี้ถามใคร และคนที่รู้จักแล้ว */
export function PeoplePage() {
  const q = usePeople();
  if (q.isPending) return <LoadingState />;
  if (q.isError) return <ErrorState error={q.error} onRetry={() => q.refetch()} />;
  const d = q.data;

  return (
    <Box sx={{ maxWidth: 720 }}>
      <Typography component="h1" variant="h5" sx={{ fontWeight: 600, mb: 2 }}>คนของคุณ</Typography>
      <Paper variant="outlined" sx={{ p: 2, mb: 3, display: "grid", gap: 1.5, gridTemplateColumns: { xs: "1fr", sm: "1fr 1fr" } }}>
        <PersonLine role="หัวหน้า" person={d.manager} />
        {d.buddy
          ? <PersonLine role="Buddy" person={d.buddy} />
          : <Box><Typography color="text.secondary" sx={{ fontSize: 13 }}>Buddy</Typography><Typography>ยังไม่มี Buddy เลือกแล้วจะขึ้นชื่อที่นี่</Typography></Box>}
      </Paper>

      <Typography component="h2" variant="h6" sx={{ fontWeight: 600, mb: 1 }}>เรื่องนี้ถามใคร</Typography>
      <Box component="ul" sx={{ listStyle: "none", m: 0, p: 0, display: "grid", gap: 1.5, mb: 3 }}>
        {d.topics.map((t) => <TopicItem key={t.id} topic={t} />)}
      </Box>

      <Typography component="h2" variant="h6" sx={{ fontWeight: 600, mb: 1 }}>คนที่รู้จักแล้ว</Typography>
      <Paper variant="outlined" sx={{ p: 2 }}>
        {d.knownPeople.length === 0
          ? <Typography>
              ยังไม่มีรายชื่อ ทำภารกิจ &quot;รู้จักคนในทีม 3 คน&quot; (เปิดวันทำงานที่ 4) แล้วจะขึ้นที่นี่{" "}
              <MuiLink component={Link} href="/me/missions">ไปหน้าภารกิจ</MuiLink>
            </Typography>
          : <Box component="ul" sx={{ m: 0, pl: 2.5 }}>
              {d.knownPeople.map((p, i) => (
                <li key={i}><Typography sx={{ overflowWrap: "anywhere" }}>{p.name} · {p.topic}</Typography></li>
              ))}
            </Box>}
      </Paper>
    </Box>
  );
}

function TopicItem({ topic: t }: { topic: HelpTopic }) {
  const [open, setOpen] = useState(false);
  const noBuddy = t.contactType === "buddy" && !t.contact;

  return (
    <Paper component="li" variant="outlined" sx={{ p: 2 }}>
      <Typography sx={{ fontWeight: 600 }}>{t.title}</Typography>
      <Typography color="text.secondary" sx={{ fontSize: 13, mb: 1 }}>{t.hint}</Typography>
      {t.contact
        ? <Box sx={{ mb: 1 }}>
            <Typography sx={{ overflowWrap: "anywhere" }}>ถาม {t.contact.label}</Typography>
            <Typography color="text.secondary" sx={{ fontSize: 13, overflowWrap: "anywhere" }}>{t.contact.contact}</Typography>
          </Box>
        : <Typography sx={{ mb: 1 }}>ยังไม่มี Buddy</Typography>}

      {t.lastAnswered && (
        <Alert severity="success" icon={false} sx={{ mb: 1 }}>
          <Typography sx={{ fontSize: 14, overflowWrap: "anywhere" }}>
            HR ตอบ: {t.lastAnswered.answer} ({thaiDate(t.lastAnswered.answeredOn ?? "")})
          </Typography>
        </Alert>
      )}
      {t.pending
        ? <Box sx={{ display: "flex", gap: 1, alignItems: "center", flexWrap: "wrap" }}>
            <StateLabel state="at_risk" label="ส่งให้ HR แล้ว รอคำตอบ" />
            <Typography color="text.secondary" sx={{ fontSize: 13 }}>ส่งเมื่อ {thaiDate(t.pending.sentOn)}</Typography>
          </Box>
        : open
          ? <AskForm topic={t} onClose={() => setOpen(false)} />
          : <Button size="small" variant="text" onClick={() => setOpen(true)} sx={{ px: 0 }}>
              {noBuddy ? "บอก HR" : "ไม่มีคนให้ถามเรื่องนี้"}
            </Button>}
    </Paper>
  );
}

/** ฟอร์มส่งถึง HR ข้อความไม่บังคับ บันทึกไม่ผ่านขึ้นข้อความในฟอร์มนี้ หน้าไม่เปลี่ยน */
function AskForm({ topic, onClose }: { topic: HelpTopic; onClose: () => void }) {
  const client = useQueryClient();
  const [note, setNote] = useState("");
  const tooLong = note.trim().length > NOTE_MAX;
  const send = useMutation({
    mutationFn: () => api("/me/no-one-to-ask", "POST", { helpTopicId: topic.id, note: note.trim() || null }),
    // ส่งสำเร็จแล้วปิดฟอร์ม ไม่งั้นพอ HR ตอบและหน้าโหลดข้อมูลใหม่ ฟอร์มจะเด้งเปิดเองใต้หัวข้อนั้น
    onSuccess: async () => {
      onClose();
      await client.invalidateQueries();
    },
  });
  const fieldMsg = send.error instanceof ApiError ? send.error.fields?.note?.[0] : undefined;

  return (
    <Box component="form" onSubmit={(e) => { e.preventDefault(); if (!tooLong) send.mutate(); }}
      sx={{ mt: 1, p: 1.5, borderRadius: 1, bgcolor: "action.hover" }}>
      <Typography sx={{ fontSize: 14, mb: 1 }}>ส่งให้ HR ช่วยหาคนตอบเรื่อง &quot;{topic.title}&quot;</Typography>
      <TextField
        label="เล่าเพิ่มให้ HR (ไม่บังคับ)" value={note} onChange={(e) => setNote(e.target.value)}
        multiline rows={3} fullWidth size="small"
        error={tooLong || !!fieldMsg}
        helperText={fieldMsg ?? `${note.trim().length}/${NOTE_MAX} ตัวอักษร`}
      />
      <Typography color="text.secondary" sx={{ fontSize: 13, mt: 1 }}>
        HR เห็นข้อความนี้คนเดียว หัวหน้าไม่เห็น และไม่ใช้ประเมินทดลองงาน
      </Typography>
      {send.isError && !fieldMsg && <Alert severity="error" sx={{ mt: 1 }}>{send.error.message}</Alert>}
      <Box sx={{ display: "flex", gap: 1, mt: 1, flexWrap: "wrap" }}>
        <Button type="submit" variant="contained" size="small" disabled={tooLong || send.isPending}>
          {send.isPending ? "กำลังส่ง..." : "ส่งให้ HR"}
        </Button>
        <Button size="small" onClick={onClose} disabled={send.isPending}>ยกเลิก</Button>
      </Box>
    </Box>
  );
}
