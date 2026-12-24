"use client";
import { useEffect, useRef } from "react";
import { Box } from "@mui/material";
import type { Segment } from "./missionsApi";

export const SPIN_MS = 4000;

/** สีช่องจากธีมเดิม ตัวเลขใช้สีที่อ่านออกบนพื้นแต่ละสี */
const COLORS = [
  { fill: "#c4a052", text: "#1d1a15" },
  { fill: "#f5ede4", text: "#1d1a15" },
  { fill: "#8c6b20", text: "#ffffff" },
  { fill: "#ffffff", text: "#1d1a15" },
] as const;

/** สีของช่องที่ i ช่องสุดท้ายต้องไม่ซ้ำกับช่องแรกที่อยู่ติดกัน */
export function segmentColor(i: number, count: number) {
  const c = i % COLORS.length;
  return COLORS[count > 1 && i === count - 1 && c === 0 ? 1 : c];
}

const R = 96;

/** จุดบนวงกลมที่มุม a องศา มุม 0 อยู่ด้านบน นับตามเข็มนาฬิกา (ตรงกับ SPEC ข้อ 8.8) */
function point(a: number, r = R) {
  const rad = (a * Math.PI) / 180;
  return [r * Math.sin(rad), -r * Math.cos(rad)] as const;
}

/** path ของช่อง ช่องกว้างเกิน 180 องศาต้องใช้ large-arc ส่วนช่องเต็มวงวาดเป็นวงกลมแทน (arc ที่จุดเริ่มกับจุดจบตรงกันจะไม่ขึ้น) */
function slice(start: number, end: number) {
  const [x1, y1] = point(start);
  const [x2, y2] = point(end);
  const large = end - start > 180 ? 1 : 0;
  return `M 0 0 L ${x1} ${y1} A ${R} ${R} 0 ${large} 1 ${x2} ${y2} Z`;
}

/**
 * วงล้อ SVG ในช่องมีแค่เลข ชื่อดูจากรายการเลขกำกับข้างๆ (decisions Phase 9 ข้อ 3)
 * rotation คือมุมสะสม หมุนไปข้างหน้าเสมอ หยุดแล้วเรียก onSettled ครั้งเดียว
 * ถ้า transitionend ไม่มา (สลับแท็บ เบราว์เซอร์ข้าม) มีตัวจับเวลากันไว้ ผลจึงขึ้นเสมอ
 * ลดการเคลื่อนไหว: ไม่มี transition ไปที่มุมสุดท้ายทันทีแล้วเรียก onSettled เลย
 */
export function PrizeWheel({ segments, rotation, spinning, reduced, onSettled }: {
  segments: Segment[]; rotation: number; spinning: boolean; reduced: boolean; onSettled: () => void;
}) {
  const done = useRef(onSettled);
  const finishRef = useRef<() => void>(() => {});
  useEffect(() => { done.current = onSettled; });

  useEffect(() => {
    if (!spinning) return;
    let fired = false;
    const finish = () => {
      if (fired) return;
      fired = true;
      done.current();
    };
    finishRef.current = finish;
    if (reduced) { finish(); return; }
    const timer = window.setTimeout(finish, SPIN_MS + 600);
    return () => { window.clearTimeout(timer); finishRef.current = () => {}; };
  }, [spinning, reduced, rotation]);

  return (
    <Box sx={{ position: "relative", width: "100%", maxWidth: 280, aspectRatio: "1", mx: "auto" }}>
      {/* ลูกศรด้านบน ชี้ลงที่ขอบวงล้อ */}
      <Box
        aria-hidden
        sx={{
          position: "absolute", top: -2, left: "50%", transform: "translateX(-50%)", zIndex: 1, width: 0, height: 0,
          borderLeft: "11px solid transparent", borderRight: "11px solid transparent", borderTop: "20px solid #2f2a20",
        }}
      />
      <Box
        component="svg" viewBox="-100 -100 200 200" aria-hidden
        onTransitionEnd={(e: React.TransitionEvent) => { if (e.target === e.currentTarget) finishRef.current(); }}
        sx={{
          width: "100%", height: "100%", display: "block",
          transform: `rotate(${rotation}deg)`,
          transition: reduced ? "none" : `transform ${SPIN_MS}ms cubic-bezier(0.15, 0.6, 0.1, 1)`,
        }}
      >
        <circle r={R + 3} fill="#5c4612" />
        {segments.map((s, i) => {
          const color = segmentColor(i, segments.length);
          const width = s.endAngle - s.startAngle;
          const [tx, ty] = point(s.startAngle + width / 2, R * 0.66);
          const size = Math.min(18, Math.max(8, width * 0.45));
          return (
            <g key={s.prizeId}>
              {width >= 359.999
                ? <circle r={R} fill={color.fill} />
                : <path d={slice(s.startAngle, s.endAngle)} fill={color.fill} stroke="#5c4612" strokeWidth={1} />}
              {width >= 6 && (
                <text
                  x={tx} y={ty} fill={color.text} fontSize={size} fontWeight={600} textAnchor="middle" dominantBaseline="central"
                >
                  {s.no}
                </text>
              )}
            </g>
          );
        })}
        <circle r={9} fill="#2f2a20" />
      </Box>
    </Box>
  );
}
