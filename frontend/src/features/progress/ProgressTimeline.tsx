"use client";
import { Box, Paper, Typography } from "@mui/material";
import { probationDay, thaiDate } from "@/lib/date";
import { ErrorState } from "@/components/ErrorState";
import { LoadingState } from "@/components/LoadingState";
import { StateLabel } from "@/components/StateLabel";
import { brand } from "@/theme/theme";
import { MilestoneList } from "./MilestoneList";
import { periodRange, type Period, useProgress, verdictState, verdictText } from "./progressApi";

/**
 * เส้นเวลารอบที่เริ่มแล้ว ใหม่สุดอยู่บน แต่ละรอบมีเป้าหมาย สิ่งที่พนักงานใหม่เขียน และฟีดแบ็ก ดูอย่างเดียว
 * ใช้ที่หน้า HR (มีนัดสำคัญด้วย) หน้าหัวหน้า และ /me/goals
 */
export function ProgressTimeline({ newHireId, title = "ความคืบหน้า", withMilestones = true }: { newHireId: string; title?: string; withMilestones?: boolean }) {
  const query = useProgress(newHireId);
  if (query.isPending) return <LoadingState />;
  if (query.isError) return <ErrorState error={query.error} onRetry={() => query.refetch()} />;
  const p = query.data;
  const started = p.periods.filter((x) => x.hasStarted).reverse();
  const upcoming = p.periods.filter((x) => !x.hasStarted);

  return (
    <Paper variant="outlined" component="section" sx={{ p: 2, my: 2 }}>
      <Typography variant="h6" component="h2">{title}</Typography>
      <Typography color="text.secondary" sx={{ fontSize: 13 }}>
        {p.dayNo >= 1 ? `${probationDay(p.dayNo)} · ` : ""}มีทั้งหมด {p.periods.length} รอบ
      </Typography>
      {withMilestones && (
        <Box sx={{ mt: 1 }}>
          <Typography sx={{ fontWeight: 600, mt: 1 }}>นัดสำคัญ</Typography>
          <MilestoneList milestones={p.milestones} today={p.today} editable={false} name={p.newHireName} />
        </Box>
      )}
      {started.length === 0 ? (
        <Typography color="text.secondary" sx={{ mt: 2 }}>ยังไม่ถึงรอบแรก รอบ 1 เริ่ม {thaiDate(p.periods[0].startsOn)}</Typography>
      ) : (
        <Box component="ol" sx={{ listStyle: "none", p: 0, m: 0, mt: 2 }}>
          {started.map((x) => <PeriodItem key={x.id} period={x} name={p.newHireName} current={x.no === p.currentPeriodNo} />)}
        </Box>
      )}
      {upcoming.length > 0 && (
        <Typography color="text.secondary" sx={{ fontSize: 13, mt: 1 }}>
          ยังไม่เริ่มอีก {upcoming.length} รอบ รอบสุดท้ายครบกำหนด {thaiDate(upcoming.at(-1)!.dueOn)}
        </Typography>
      )}
    </Paper>
  );
}

function PeriodItem({ period: x, name, current }: { period: Period; name: string; current: boolean }) {
  return (
    <Box component="li" sx={{ pl: 2, pb: 2, borderLeft: 3, borderColor: current ? brand.gold : "divider" }}>
      <Box sx={{ display: "flex", gap: 1, alignItems: "center", flexWrap: "wrap" }}>
        <Typography sx={{ fontWeight: 600 }}>รอบ {x.no}{current ? " (รอบนี้)" : ""}</Typography>
        <Typography color="text.secondary" sx={{ fontSize: 13 }}>{periodRange(x)}</Typography>
        {x.feedback ? (
          <StateLabel state={verdictState(x.feedback.verdict)} label={verdictText[x.feedback.verdict]} />
        ) : x.isOverdue ? (
          <StateLabel state="blocked" label="เลยกำหนด ยังไม่มีฟีดแบ็ก" />
        ) : (
          <Typography color="text.secondary" sx={{ fontSize: 13 }}>ยังไม่มีฟีดแบ็ก</Typography>
        )}
      </Box>
      {x.goals.map((g) => (
        <Typography key={g.id} sx={{ fontSize: 13 }}>เป้าหมาย: {g.title} ({g.done ? "เสร็จแล้ว" : "ยังไม่เสร็จ"})</Typography>
      ))}
      {x.update && (
        <Typography sx={{ fontSize: 13 }}>
          {name}เขียน: {x.update.finished}{x.update.stuckWith ? ` · ติดเรื่อง: ${x.update.stuckWith}` : ""}
        </Typography>
      )}
      {x.feedback && (
        <Typography sx={{ fontSize: 13 }}>
          ฟีดแบ็ก ({thaiDate(x.feedback.givenOn)}): {x.feedback.message}
          {x.feedback.nextStep ? ` · ขั้นต่อไป: ${x.feedback.nextStep}` : ""}
        </Typography>
      )}
    </Box>
  );
}
