"use client";
import { Box, Button, Paper, Typography } from "@mui/material";
import Link from "next/link";
import { LoadingState } from "@/components/LoadingState";
import { ErrorState } from "@/components/ErrorState";
import { usePeople, type Contact } from "./peopleApi";

/** การ์ด "คนของคุณ" ในหน้าแรกของพนักงานใหม่ แสดงเหมือนกันทั้งก่อนและหลังวันเริ่มงาน */
export function PeopleCard() {
  const q = usePeople();
  return (
    <Paper variant="outlined" sx={{ p: 2, mb: 2 }}>
      <Typography component="h2" sx={{ fontWeight: 600, mb: 1 }}>คนของคุณ</Typography>
      {q.isPending && <LoadingState />}
      {q.isError && <ErrorState error={q.error} onRetry={() => q.refetch()} />}
      {q.data && (
        <>
          <Box sx={{ display: "grid", gap: 1.5, mb: 1.5 }}>
            <PersonLine role="หัวหน้า" person={q.data.manager} />
            {q.data.buddy
              ? <PersonLine role="Buddy" person={q.data.buddy} />
              : <Box>
                  <Typography color="text.secondary" sx={{ fontSize: 13 }}>Buddy</Typography>
                  <Typography>ยังไม่มี Buddy เลือกแล้วจะขึ้นชื่อที่นี่</Typography>
                </Box>}
          </Box>
          <Button component={Link} href="/me/people" variant="outlined" size="small">เรื่องนี้ถามใคร</Button>
        </>
      )}
    </Paper>
  );
}

export function PersonLine({ role, person }: { role: string; person: Contact }) {
  return (
    <Box sx={{ minWidth: 0 }}>
      <Typography color="text.secondary" sx={{ fontSize: 13 }}>{role}</Typography>
      <Typography sx={{ fontWeight: 500, overflowWrap: "anywhere" }}>{person.label}</Typography>
      <Typography color="text.secondary" sx={{ fontSize: 13, overflowWrap: "anywhere" }}>{person.contact}</Typography>
    </Box>
  );
}
