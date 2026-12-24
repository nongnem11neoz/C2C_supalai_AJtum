"use client";
import { Box, Typography } from "@mui/material";
import { StateLabel } from "@/components/StateLabel";
import { feelings, itemNames, itemStates, type AskNote, type Day1Note, type HelloNote, type ItemCode, type MeetNote } from "./missionsApi";

/** คำตอบที่ส่งแล้ว แบบอ่านอย่างเดียว ใช้ทั้งหน้าพนักงานใหม่และการ์ดของ HR หัวหน้า */

export function HelloAnswer({ note }: { note: HelloNote }) {
  return (
    <Box>
      {note.nickname && <Typography color="text.secondary" sx={{ fontSize: 13 }}>ชื่อเล่น: {note.nickname}</Typography>}
      <Typography sx={{ whiteSpace: "pre-wrap", overflowWrap: "anywhere" }}>{note.intro}</Typography>
    </Box>
  );
}

const stateKind = { ready: "ready", late: "at_risk", missing: "blocked" } as const;

/** รายงานวันแรก ป้ายสถานะมีข้อความเสมอ ความรู้สึกเป็นคำ ไม่ใส่สี (decisions Phase 8 ข้อ 7) */
export function Day1Answer({ note }: { note: Day1Note }) {
  return (
    <Box>
      <Box component="ul" sx={{ listStyle: "none", m: 0, p: 0, display: "grid", gap: 0.5 }}>
        {(Object.keys(itemNames) as ItemCode[]).map((code) => {
          const state = note.items[code] as keyof typeof itemStates;
          return (
            <Box component="li" key={code} sx={{ display: "flex", flexWrap: "wrap", gap: 1, alignItems: "center" }}>
              <Typography sx={{ minWidth: 110 }}>{itemNames[code]}</Typography>
              <StateLabel state={stateKind[state] ?? "at_risk"} label={itemStates[state] ?? state} />
            </Box>
          );
        })}
      </Box>
      <Typography sx={{ mt: 1 }}>ความรู้สึก: {feelings[note.feeling - 1] ?? "-"}</Typography>
      {note.note && <Typography sx={{ whiteSpace: "pre-wrap", overflowWrap: "anywhere" }}>เล่าเพิ่ม: {note.note}</Typography>}
    </Box>
  );
}

export function AskAnswer({ note }: { note: AskNote }) {
  return (
    <Box component="ol" sx={{ m: 0, pl: 2.5 }}>
      {note.questions.map((q, i) => <li key={i}><Typography sx={{ overflowWrap: "anywhere" }}>{q}</Typography></li>)}
    </Box>
  );
}

export function MeetAnswer({ note }: { note: MeetNote }) {
  return (
    <Box component="ul" sx={{ m: 0, pl: 2.5 }}>
      {note.people.map((p) => (
        <li key={p.name}><Typography sx={{ overflowWrap: "anywhere" }}>{p.name} <Typography component="span" color="text.secondary">· {p.topic}</Typography></Typography></li>
      ))}
    </Box>
  );
}
