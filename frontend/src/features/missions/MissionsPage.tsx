"use client";
import { useState } from "react";
import { Alert, Box, Button, ButtonBase, Collapse, Paper, Typography } from "@mui/material";
import ExpandMoreIcon from "@mui/icons-material/ExpandMore";
import { thaiDate } from "@/lib/date";
import { ErrorState } from "@/components/ErrorState";
import { LoadingState } from "@/components/LoadingState";
import { brand } from "@/theme/theme";
import { ASK_NOTE, useMissions, whoSees, type Mission } from "./missionsApi";
import { MissionForm } from "./MissionForms";
import { AskAnswer, Day1Answer, HelloAnswer, MeetAnswer } from "./MissionAnswers";

/**
 * หน้า /me/missions ส่วนภารกิจและตั๋ว (วงล้อทำใน Phase 9) ภารกิจที่ทำได้ตอนนี้อยู่บนสุด กางฟอร์มแค่อันแรก
 * อันอื่นกดเปิดได้ ฟอร์มที่พับไว้ยังอยู่ในหน้า ข้อความที่พิมพ์ค้างจึงไม่หาย (decisions Phase 8 ข้อ 1)
 */
export function MissionsPage() {
  const q = useMissions();
  const [picked, setPicked] = useState<string | null>(null);
  const [sent, setSent] = useState<string | null>(null);

  if (q.isPending) return <LoadingState />;
  if (q.isError) return <ErrorState error={q.error} onRetry={() => q.refetch()} />;
  const d = q.data;
  const open = d.missions.filter((m) => m.state === "open");
  const locked = d.missions.filter((m) => m.state === "locked");
  const done = d.missions.filter((m) => m.state === "done");
  // อันที่กดเปิดไว้ส่งไปแล้ว ให้กางอันแรกที่ยังทำได้แทน
  const expanded = open.some((m) => m.code === picked) ? picked : open[0]?.code;

  return (
    <Box sx={{ maxWidth: 760 }}>
      <Typography component="h1" variant="h5" sx={{ fontWeight: 600, mb: 2 }}>ภารกิจ</Typography>
      <Paper variant="outlined" sx={{ p: 2, mb: 2 }}>
        <Typography sx={{ fontSize: 17, fontWeight: 600 }}>ตั๋วที่มี {d.ticketsLeft} ใบ</Typography>
        <Typography>ส่งภารกิจครั้งแรกได้ตั๋ว 1 ใบ ได้ตั๋วเพราะส่ง ไม่เกี่ยวกับว่าตอบอะไร</Typography>
        <Typography color="text.secondary" sx={{ fontSize: 13 }}>เรื่องในหน้านี้ไม่ใช้ประเมินทดลองงาน</Typography>
      </Paper>
      <Box aria-live="polite">
        {sent && <Alert severity="success" sx={{ mb: 2 }} onClose={() => setSent(null)}>ส่ง &quot;{sent}&quot; แล้ว ได้ตั๋ว 1 ใบ</Alert>}
      </Box>

      {open.length > 0 && (
        <Section title="ทำได้ตอนนี้">
          {open.map((m) => (
            <OpenMission
              key={m.code} mission={m} expanded={m.code === expanded}
              onOpen={() => setPicked(m.code)} onDone={(title) => { setSent(title); setPicked(null); }}
            />
          ))}
        </Section>
      )}
      {locked.length > 0 && (
        <Section title="ยังไม่เปิด">
          <Paper variant="outlined" component="ul" sx={{ listStyle: "none", m: 0, px: 2, py: 0.5 }}>
            {locked.map((m) => (
              <Row key={m.code} title={m.title}>
                <Typography color="text.secondary">เปิด {m.opensOn ? thaiDate(m.opensOn) : ""}</Typography>
              </Row>
            ))}
          </Paper>
        </Section>
      )}
      {done.length > 0 && (
        <Section title="ส่งแล้ว">
          <Paper variant="outlined" component="ul" sx={{ listStyle: "none", m: 0, px: 2, py: 0.5 }}>
            {done.map((m) => <DoneMission key={m.code} mission={m} />)}
          </Paper>
        </Section>
      )}
    </Box>
  );
}

function Section({ title, children }: { title: string; children: React.ReactNode }) {
  return (
    <Box component="section" sx={{ mb: 3 }}>
      <Typography component="h2" variant="h6" sx={{ fontWeight: 600, mb: 1 }}>{title}</Typography>
      <Box sx={{ display: "grid", gap: 1.5 }}>{children}</Box>
    </Box>
  );
}

function Row({ title, children }: { title: string; children: React.ReactNode }) {
  return (
    <Box component="li" sx={{ py: 1.25, borderTop: 1, borderColor: "divider", "&:first-of-type": { borderTop: 0 } }}>
      <Box sx={{ display: "flex", flexWrap: "wrap", justifyContent: "space-between", alignItems: "center", gap: 1 }}>
        <Typography sx={{ fontWeight: 500 }}>{title}</Typography>
        {children}
      </Box>
    </Box>
  );
}

/** ภารกิจที่ทำได้ อันที่พับไว้ทั้งแถวเป็นปุ่มกดเปิด (ไม่มีปุ่มซ้ำทุกการ์ด) Collapse ไม่ถอดฟอร์มออก ข้อความจึงยังอยู่ */
function OpenMission({ mission, expanded, onOpen, onDone }: { mission: Mission; expanded: boolean; onOpen: () => void; onDone: (title: string) => void }) {
  const formId = `mission-form-${mission.code}`;
  return (
    <Paper variant="outlined" sx={{ border: `${expanded ? 2 : 1}px solid ${brand.gold}` }}>
      {expanded ? (
        <Typography component="h3" sx={{ fontSize: 17, fontWeight: 600, px: 2, pt: 2 }}>{mission.title}</Typography>
      ) : (
        <ButtonBase
          onClick={onOpen} aria-expanded={false} aria-controls={formId}
          sx={{ width: "100%", justifyContent: "space-between", textAlign: "left", px: 2, py: 1.5, borderRadius: 2, gap: 1 }}
        >
          <Typography component="h3" sx={{ fontSize: 17, fontWeight: 600 }}>{mission.title}</Typography>
          <Box sx={{ display: "flex", alignItems: "center", color: brand.goldText, fontSize: 13, flexShrink: 0 }}>
            กรอก <ExpandMoreIcon fontSize="small" />
          </Box>
        </ButtonBase>
      )}
      <Collapse in={expanded} id={formId}>
        <Box sx={{ px: 2, pb: 2, pt: 1.5 }}>
          <MissionForm code={mission.code} onDone={onDone} />
        </Box>
      </Collapse>
    </Paper>
  );
}

/** ภารกิจที่ส่งแล้ว กด "ดูคำตอบ" เพื่อดูคำตอบของตัวเอง */
function DoneMission({ mission: m }: { mission: Mission }) {
  const [show, setShow] = useState(false);
  return (
    <Row title={m.title}>
      <Box sx={{ display: "flex", alignItems: "center", gap: 1 }}>
        <Typography color="text.secondary" sx={{ fontSize: 13 }}>ส่งแล้ว {m.submittedOn ? thaiDate(m.submittedOn) : ""}</Typography>
        <Button size="small" onClick={() => setShow((s) => !s)} aria-expanded={show}>{show ? "ซ่อนคำตอบ" : "ดูคำตอบ"}</Button>
      </Box>
      <Collapse in={show} sx={{ width: "100%" }} unmountOnExit>
        <Box sx={{ pt: 1 }}>
          {m.hello && <HelloAnswer note={m.hello} />}
          {m.day1Report && <Day1Answer note={m.day1Report} />}
          {m.askManager && <AskAnswer note={m.askManager} />}
          {m.meetThree && <MeetAnswer note={m.meetThree} />}
          <Typography color="text.secondary" sx={{ fontSize: 13, mt: 0.5 }}>{whoSees[m.code]}</Typography>
        </Box>
      </Collapse>
      {/* ในระบบไม่มีช่องให้หัวหน้าตอบ บอกไว้ตลอดว่าจะได้คำตอบตอนคุย พนักงานใหม่จะได้ไม่รอ */}
      {m.code === "ask_manager" && <Typography color="text.secondary" sx={{ fontSize: 13, width: "100%" }}>{ASK_NOTE}</Typography>}
    </Row>
  );
}
