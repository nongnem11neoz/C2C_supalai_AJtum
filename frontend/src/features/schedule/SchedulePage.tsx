"use client";
import { useEffect, useRef, useState } from "react";
import Link from "next/link";
import { Box, Button, Checkbox, Link as MuiLink, Paper, Typography } from "@mui/material";
import { thaiDate } from "@/lib/date";
import { ErrorState } from "@/components/ErrorState";
import { LoadingState } from "@/components/LoadingState";
import { StateLabel } from "@/components/StateLabel";
import { brand } from "@/theme/theme";
import { timeRange, useSchedule, useTick, weekRange, type Schedule, type ScheduleGroup, type ScheduleItem } from "./scheduleApi";

const TODAY_ID = "schedule-today";

/**
 * หน้า /me/schedule (SPEC ข้อ 8.4) วันแรกรายชั่วโมง วันที่ 2–5 รายวันใต้ "สัปดาห์แรก" สัปดาห์ที่ 2–4 รายสัปดาห์
 * API จัดกลุ่มมาให้แล้ว หน้านี้แสดงตามที่ได้ ไม่คิดวันที่เอง เลยวันทำการที่ 20 แล้วแสดงสรุปเดือนแรกแทน
 */
export function SchedulePage() {
  const q = useSchedule();
  const [errors, setErrors] = useState<Record<string, string>>({});
  const tick = useTick((id, message) => setErrors((e) => ({ ...e, [id]: message })));

  // เลื่อนไปที่วันนี้ครั้งเดียวตอนเปิดหน้า ติ๊กแล้วข้อมูลโหลดใหม่ก็ไม่เลื่อนอีก หน้าจะได้ไม่กระโดด
  const scrolled = useRef(false);
  const loaded = !!q.data;
  useEffect(() => {
    if (!loaded || scrolled.current) return;
    scrolled.current = true;
    // แถวในกลุ่มรายสัปดาห์ไว้กลางจอ จะได้เห็นหัวกลุ่มด้วย กลุ่มรายวันเลื่อนให้หัวกลุ่มอยู่บนสุด
    const target = document.getElementById(TODAY_ID);
    target?.scrollIntoView({ block: target.tagName === "LI" ? "center" : "start" });
  }, [loaded]);

  if (q.isPending) return <LoadingState />;
  if (q.isError) return <ErrorState error={q.error} onRetry={() => q.refetch()} />;
  const d = q.data;

  const onTick = (item: ScheduleItem, done: boolean) => {
    setErrors(({ [item.id]: _, ...rest }) => rest);
    tick.mutate({ id: item.id, done });
  };
  const row = { today: d.today, errors, onTick };
  const [first, ...rest] = d.groups;
  const days = rest.filter((g) => g.kind === "day");
  const weeks = rest.filter((g) => g.kind === "week");

  return (
    <Box sx={{ maxWidth: 760 }}>
      <Typography component="h1" variant="h5" sx={{ fontWeight: 600 }}>ตารางเดือนแรก</Typography>
      <Typography color="text.secondary">เริ่มงาน {thaiDate(d.startDate)}</Typography>
      <Typography color="text.secondary" sx={{ fontSize: 13, mb: 2 }}>
        รายการที่ติ๊กเห็นแค่คุณ ใช้ช่วยจำ ไม่ใช้ประเมินทดลองงาน
        {!d.isFinished && d.today < d.startDate && " · ติ๊กได้เมื่อถึงวันของแต่ละรายการ"}
      </Typography>

      {d.isFinished && d.summary ? (
        <Summary summary={d.summary} />
      ) : (
        <>
          {first && <Group group={first} title={`วันแรก · ${thaiDate(first.from)}`} {...row} />}
          {days.length > 0 && (
            <>
              <Typography component="h2" variant="h6" sx={{ fontWeight: 600, mt: 3, mb: 1 }}>สัปดาห์แรก</Typography>
              {days.map((g) => <Group key={g.from} group={g} title={thaiDate(g.from)} heading="h3" {...row} />)}
            </>
          )}
          {weeks.map((g) => <Group key={g.from} group={g} title={`สัปดาห์ที่ ${g.weekNo} · ${weekRange(g.from, g.to)}`} showDate {...row} />)}
        </>
      )}
    </Box>
  );
}

type RowProps = { today: string; errors: Record<string, string>; onTick: (item: ScheduleItem, done: boolean) => void };

/**
 * กลุ่ม 1 กลุ่ม กลุ่มที่มีวันนี้ได้กรอบทองหนาและป้าย "วันนี้" ในกลุ่มรายสัปดาห์แถวของวันนี้เด่นด้วย
 * กลุ่มรายวันที่เป็นวันนี้ใช้ทั้งกลุ่มเป็นจุดเลื่อนไป กลุ่มรายสัปดาห์ใช้แถวแรกของวันนี้
 */
function Group({ group, title, heading = "h2", showDate = false, today, errors, onTick }:
  { group: ScheduleGroup; title: string; heading?: "h2" | "h3"; showDate?: boolean } & RowProps) {
  const isWeek = group.kind === "week";
  const firstToday = isWeek ? group.items.find((i) => i.date === today)?.id : undefined;
  const groupIsTarget = group.isToday && (!isWeek || !firstToday);
  return (
    <Paper
      variant="outlined"
      component="section"
      id={groupIsTarget ? TODAY_ID : undefined}
      sx={{ p: 2, mb: 1.5, scrollMarginTop: 16, ...(group.isToday && { border: 2, borderColor: brand.gold }) }}
    >
      <Box sx={{ display: "flex", flexWrap: "wrap", alignItems: "center", gap: 1, mb: group.items.length ? 1 : 0 }}>
        <Typography component={heading} sx={{ fontSize: 17, fontWeight: 600 }}>{title}</Typography>
        {group.isToday && <TodayChip label={isWeek ? "สัปดาห์นี้" : "วันนี้"} />}
      </Box>
      {group.items.length === 0 && <Typography color="text.secondary">ไม่มีนัดในวันนี้</Typography>}
      {isWeek && group.isToday && !firstToday && <Typography color="text.secondary" sx={{ mb: 1 }}>วันนี้ไม่มีนัด</Typography>}
      <Box component="ul" sx={{ listStyle: "none", m: 0, p: 0 }}>
        {group.items.map((i) => (
          <Row
            key={i.id} item={i} showDate={showDate} error={errors[i.id]} onTick={onTick}
            highlight={isWeek && i.date === today} anchor={i.id === firstToday}
          />
        ))}
      </Box>
    </Paper>
  );
}

/**
 * รายการ 1 แถว ช่องติ๊กอยู่หน้าชื่อ (ไม่มีปุ่มหรือคำซ้ำทุกแถว) รายการที่ยังไม่ถึงวันไม่มีช่องติ๊ก
 * ติ๊กแล้วตัวหนังสือเป็นสีรองที่ยังอ่านออกและมีป้าย "เรียบร้อย" รายการที่ผ่านวันแล้วแต่ยังไม่ติ๊กใช้สีปกติ
 */
function Row({ item, showDate, highlight, anchor, error, onTick }:
  { item: ScheduleItem; showDate: boolean; highlight: boolean; anchor: boolean; error?: string; onTick: RowProps["onTick"] }) {
  const labelId = `schedule-item-${item.id}`;
  return (
    <Box
      component="li"
      id={anchor ? TODAY_ID : undefined}
      sx={{
        display: "grid", gridTemplateColumns: "42px 1fr", alignItems: "start", py: 1, borderTop: 1, borderColor: "divider",
        "&:first-of-type": { borderTop: 0 }, scrollMarginTop: 16,
        ...(highlight && { bgcolor: brand.header, borderRadius: 1, borderTop: 0, mx: -1, px: 1 }),
      }}
    >
      <Box sx={{ mt: -0.75, ml: -1 }}>
        {item.canTick && (
          <Checkbox
            checked={item.done}
            onChange={(e) => onTick(item, e.target.checked)}
            slotProps={{ input: { "aria-labelledby": labelId } }}
          />
        )}
      </Box>
      <Box sx={{ minWidth: 0, color: item.done ? "text.secondary" : "text.primary" }}>
        <Box sx={{ display: "flex", flexWrap: "wrap", alignItems: "center", columnGap: 1 }}>
          <Typography sx={{ fontWeight: 600, color: "inherit" }}>
            {showDate && `${thaiDate(item.date)} · `}{timeRange(item)}
          </Typography>
          {highlight && <TodayChip label="วันนี้" />}
          {item.done && <StateLabel state="ready" label="เรียบร้อย" />}
        </Box>
        <Typography id={labelId} sx={{ color: "inherit" }}>{item.title}</Typography>
        <Typography sx={{ fontSize: 13, color: "text.secondary" }}>{item.place}</Typography>
        {error && <Typography role="alert" sx={{ fontSize: 13, color: "error.main", mt: 0.5 }}>{error}</Typography>}
      </Box>
    </Box>
  );
}

/** ป้าย "วันนี้" สีทองของระบบ ไม่ใช้สีสถานะ จะได้ไม่ดูเหมือนเตือน */
function TodayChip({ label }: { label: string }) {
  return (
    <Box component="span" sx={{ px: 1, py: 0.25, borderRadius: "6px", fontSize: 13, fontWeight: 600, color: brand.goldText, border: 1, borderColor: brand.gold, bgcolor: "#fff" }}>
      {label}
    </Box>
  );
}

/** สรุปเดือนแรก ใช้คำว่า "ติ๊กว่าเรียบร้อยไว้" เพราะอาจทำแล้วแต่ลืมติ๊ก ไม่มีคำหรือสีที่ตำหนิ (decisions Phase 7 ข้อ 9) */
function Summary({ summary }: { summary: NonNullable<Schedule["summary"]> }) {
  return (
    <Paper variant="outlined" component="section" sx={{ p: 2, borderColor: brand.gold }}>
      <Typography component="h2" variant="h6" sx={{ fontWeight: 600, mb: 1 }}>สรุปเดือนแรก</Typography>
      <Typography>ติ๊กว่าเรียบร้อยไว้ {summary.tickedCount} จาก {summary.totalCount} รายการ</Typography>
      <Typography>ฟีดแบ็กจากหัวหน้าในเดือนแรก {summary.feedbackCount} ครั้ง</Typography>

      <Typography component="h3" sx={{ fontSize: 15, fontWeight: 600, mt: 2 }}>คนที่รู้จักแล้ว</Typography>
      {summary.knownPeople.length > 0 ? (
        <Box component="ul" sx={{ m: 0, pl: 2.5 }}>
          {summary.knownPeople.map((p) => (
            <li key={p.name}><Typography>{p.name}{p.topic && <Typography component="span" color="text.secondary"> · {p.topic}</Typography>}</Typography></li>
          ))}
        </Box>
      ) : (
        <Typography color="text.secondary">
          ยังไม่ได้บันทึกคนที่รู้จัก ทำภารกิจ &quot;รู้จักคนในทีม 3 คน&quot; แล้วจะขึ้นที่นี่{" "}
          <MuiLink component={Link} href="/me/missions">ไปหน้าภารกิจ</MuiLink>
        </Typography>
      )}

      <Typography sx={{ mt: 2 }}>หลังจากนี้จะมีเป้าหมายกับฟีดแบ็กทุก 2 สัปดาห์จนครบ 119 วัน</Typography>
      <Button component={Link} href="/me/goals" variant="outlined" sx={{ mt: 1 }}>ดูเป้าหมาย</Button>
    </Paper>
  );
}
