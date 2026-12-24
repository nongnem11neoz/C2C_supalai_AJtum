"use client";
import Link from "next/link";
import { Box, Link as MuiLink, Paper, Typography } from "@mui/material";
import { thaiDate } from "@/lib/date";
import { ErrorState } from "@/components/ErrorState";
import { LoadingState } from "@/components/LoadingState";
import { useMissions } from "./missionsApi";

const PATH = "/me/missions";

/**
 * ภารกิจบนหน้าแรก: ภารกิจที่ทำได้ตอนนี้, ไม่มีบอกภารกิจถัดไปและวันเปิด, ทำครบแล้วเหลือบรรทัดเดียว (decisions Phase 8 ข้อ 6)
 */
export function MissionsCard() {
  const q = useMissions();
  if (q.isPending) return <LoadingState />;
  if (q.isError) return <ErrorState error={q.error} onRetry={() => q.refetch()} />;
  const d = q.data;
  const open = d.missions.filter((m) => m.state === "open");
  const next = d.missions.find((m) => m.state === "locked");
  const tickets = `ตั๋ว ${d.ticketsLeft} ใบ`;

  if (open.length === 0 && !next) {
    return (
      <Box component="section" sx={{ my: 2, px: 2, py: 1.25, border: 1, borderColor: "divider", borderRadius: 2, display: "flex", flexWrap: "wrap", gap: 1, alignItems: "baseline" }}>
        <Typography>ทำภารกิจครบแล้ว · {tickets}</Typography>
        <MuiLink component={Link} href={d.ticketsLeft > 0 ? `${PATH}#wheel` : PATH}>{d.ticketsLeft > 0 ? "ไปหมุนวงล้อ" : "ดูคำตอบและคูปอง"}</MuiLink>
      </Box>
    );
  }

  return (
    <Paper variant="outlined" component="section" sx={{ p: 2, my: 2 }}>
      <Box sx={{ display: "flex", flexWrap: "wrap", justifyContent: "space-between", gap: 1 }}>
        <Typography variant="h6" component="h2">ภารกิจ</Typography>
        <Typography color="text.secondary">{tickets}</Typography>
      </Box>
      {open.length > 0 ? (
        <>
          <Typography color="text.secondary" sx={{ fontSize: 13 }}>ทำได้ตอนนี้</Typography>
          <Box component="ul" sx={{ m: 0, pl: 2.5 }}>
            {open.map((m) => <li key={m.code}><Typography>{m.title}</Typography></li>)}
          </Box>
          <MuiLink component={Link} href={PATH} sx={{ display: "inline-block", mt: 1 }}>ไปทำภารกิจ</MuiLink>
        </>
      ) : (
        next && (
          <>
            <Typography sx={{ mt: 0.5 }}>ภารกิจถัดไป: {next.title} เปิด {next.opensOn ? thaiDate(next.opensOn) : ""}</Typography>
            <MuiLink component={Link} href={PATH} sx={{ display: "inline-block", mt: 1 }}>ดูภารกิจทั้งหมด</MuiLink>
          </>
        )
      )}
    </Paper>
  );
}
