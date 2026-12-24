"use client";
import { Box, Paper, Typography } from "@mui/material";
import { useMe } from "@/lib/session";
import { ErrorState } from "@/components/ErrorState";
import { LoadingState } from "@/components/LoadingState";
import { useMissionNotes, type HrNotes } from "./missionsApi";
import { AskAnswer, Day1Answer, HelloAnswer } from "./MissionAnswers";

/**
 * สิ่งที่พนักงานใหม่ส่งมาในหน้ารายละเอียดของ HR และหัวหน้า API กรองตามบทบาทแล้ว
 * หัวหน้าได้แค่แนะนำตัวและคำถาม การ์ดนี้จึงไม่มีคำว่ารายงานวันแรก ความรู้สึก หรือตั๋วในหน้าหัวหน้าเลย
 */
export function MissionNotesCard({ newHireId }: { newHireId: string }) {
  const { data: me } = useMe();
  const q = useMissionNotes(newHireId);
  if (q.isPending || !me) return <LoadingState />;
  if (q.isError) return <ErrorState error={q.error} onRetry={() => q.refetch()} />;
  const n = q.data;
  const hr = me.role === "hr" ? (n as HrNotes) : null;

  return (
    <Paper variant="outlined" component="section" sx={{ p: 2, my: 2 }}>
      <Typography variant="h6" component="h2" sx={{ mb: 1 }}>สิ่งที่{n.name}ส่งมา</Typography>
      <Part title={`${n.name}แนะนำตัว`} sent={!!n.hello}>{n.hello && <HelloAnswer note={n.hello} />}</Part>
      {hr && (
        <Part title="รายงานวันแรก (HR เห็นคนเดียว)" sent={!!hr.day1Report}>{hr.day1Report && <Day1Answer note={hr.day1Report} />}</Part>
      )}
      <Part title={hr ? "คำถาม 3 ข้อที่จะคุยกับหัวหน้า" : `คำถามที่${n.name}อยากคุยกับคุณ`} sent={!!n.askManager}>
        {n.askManager && <AskAnswer note={n.askManager} />}
      </Part>
      {hr && <Typography color="text.secondary" sx={{ mt: 1 }}>ได้ตั๋วทั้งหมด {hr.ticketCount} ใบ</Typography>}
    </Paper>
  );
}

function Part({ title, sent, children }: { title: string; sent: boolean; children: React.ReactNode }) {
  return (
    <Box sx={{ py: 1.25, borderTop: 1, borderColor: "divider", "&:first-of-type": { borderTop: 0 } }}>
      <Typography component="h3" sx={{ fontWeight: 600, mb: 0.5 }}>{title}</Typography>
      {sent ? children : <Typography color="text.secondary">ยังไม่ได้ส่ง</Typography>}
    </Box>
  );
}
