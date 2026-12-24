"use client";
import { useEffect, useRef, useState } from "react";
import { Alert, Box, Button, Link as MuiLink, Paper, Typography } from "@mui/material";
import Link from "next/link";
import { useQueryClient } from "@tanstack/react-query";
import { api } from "@/lib/api-client";
import { thaiDate } from "@/lib/date";
import { LoadingState } from "@/components/LoadingState";
import { ErrorState } from "@/components/ErrorState";
import { StateLabel } from "@/components/StateLabel";
import { topicAnchor, unreadAnswers, usePeople, type HelpTopic, type People } from "./peopleApi";
import { PersonLine } from "./PeopleCard";
import { HelpBox } from "./HelpBox";

/** หน้า /me/people: คนของคุณ เรื่องนี้ถามใคร และคนที่รู้จักแล้ว */
export function PeoplePage() {
  const q = usePeople();
  const newIds = useMarkAnswersRead(q.data);
  const [help, setHelp] = useState({ open: false, topicId: "", sent: null as string | null });
  const box = useRef<HTMLDivElement>(null);

  // มาจากปุ่ม "ดูคำตอบ" (#topic-...) ตอนเปลี่ยนหน้าข้อมูลยังไม่มา จึงเลื่อนเองหลังโหลดเสร็จ
  const loaded = !!q.data;
  useEffect(() => {
    if (!loaded || !window.location.hash.startsWith("#topic-")) return;
    document.getElementById(window.location.hash.slice(1))?.scrollIntoView({ block: "start" });
  }, [loaded]);

  if (q.isPending) return <LoadingState />;
  if (q.isError) return <ErrorState error={q.error} onRetry={() => q.refetch()} />;
  const d = q.data;

  /** การ์ดหัวข้อ Buddy ที่ยังไม่มี Buddy เปิดฟอร์มเดียวกันโดยเลือกหัวข้อให้แล้ว และเลื่อนไปที่ฟอร์ม */
  const askFor = (topicId: string) => {
    setHelp({ open: true, topicId, sent: null });
    requestAnimationFrame(() => box.current?.scrollIntoView({ behavior: "smooth", block: "start" }));
  };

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
      <HelpBox
        ref={box} topics={d.topics} {...help}
        onOpen={() => setHelp({ open: true, topicId: "", sent: null })}
        onTopic={(topicId) => setHelp((h) => ({ ...h, topicId }))}
        onClose={() => setHelp({ open: false, topicId: "", sent: null })}
        onSent={(title) => setHelp({ open: false, topicId: "", sent: title })}
      />
      <Box component="ul" sx={{ listStyle: "none", m: 0, p: 0, display: "grid", gap: 1.5, mb: 3 }}>
        {d.topics.map((t) => <TopicItem key={t.id} topic={t} isNew={!!t.lastAnswered && newIds.has(t.lastAnswered.id)} onAsk={askFor} />)}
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

/**
 * เปิดหน้านี้แล้วถือว่าอ่านคำตอบของ HR แล้ว (ตัวเลขบนกระดิ่งและแถบหน้าแรกหาย)
 * แต่จำไว้ว่าอันไหนเป็นของใหม่ ให้ป้าย "ใหม่" ค้างจนออกจากหน้า ส่งครั้งเดียวต่อคำตอบ ไม่วนซ้ำเมื่อข้อมูลโหลดใหม่
 */
function useMarkAnswersRead(people: People | undefined) {
  const client = useQueryClient();
  const [newIds, setNewIds] = useState<Set<string>>(() => new Set());
  const sent = useRef(new Set<string>());

  useEffect(() => {
    const unread = unreadAnswers(people).filter((u) => !sent.current.has(u.askId));
    if (unread.length === 0) return;
    unread.forEach((u) => sent.current.add(u.askId));
    setNewIds((s) => new Set([...s, ...unread.map((u) => u.askId)]));
    // allSettled ไม่ reject เลย ถ้าบันทึกไม่สำเร็จหน้ายังใช้ต่อได้ กระดิ่งแค่ยังนับอยู่จนเปิดหน้านี้ครั้งหน้า
    void Promise.allSettled(unread.map((u) => api(`/me/no-one-to-ask/${u.askId}/read`, "POST")))
      .then(() => client.invalidateQueries({ queryKey: ["me-people"] }));
  }, [people, client]);

  return newIds;
}

function TopicItem({ topic: t, isNew, onAsk }: { topic: HelpTopic; isNew: boolean; onAsk: (topicId: string) => void }) {
  const noBuddy = t.contactType === "buddy" && !t.contact;

  return (
    <Paper component="li" id={topicAnchor(t.id)} variant="outlined" sx={{ p: 2, scrollMarginTop: 80 }}>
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
          {isNew && <StateLabel state="ready" label="ใหม่" />}
          <Typography sx={{ fontSize: 14, overflowWrap: "anywhere", mt: isNew ? 0.5 : 0 }}>
            HR ตอบ: {t.lastAnswered.answer} ({thaiDate(t.lastAnswered.answeredOn ?? "")})
          </Typography>
        </Alert>
      )}
      {t.pending && (
        <Box sx={{ display: "flex", gap: 1, alignItems: "center", flexWrap: "wrap" }}>
          <StateLabel state="at_risk" label="ส่งให้ HR แล้ว รอคำตอบ" />
          <Typography color="text.secondary" sx={{ fontSize: 13 }}>ส่งเมื่อ {thaiDate(t.pending.sentOn)}</Typography>
        </Box>
      )}
      {noBuddy && !t.pending && <Button size="small" variant="outlined" onClick={() => onAsk(t.id)}>ให้ HR ช่วย</Button>}
    </Paper>
  );
}
