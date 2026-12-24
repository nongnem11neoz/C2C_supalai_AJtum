"use client";
import { useState } from "react";
import { Alert, Box, Button, Paper, TextField, Typography } from "@mui/material";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api } from "@/lib/api-client";
import type { components } from "@/lib/api-types";
import { probationDay, thaiDate } from "@/lib/date";
import { useMe } from "@/lib/session";
import { ErrorState } from "@/components/ErrorState";
import { LoadingState } from "@/components/LoadingState";
import { BuddyPickerButton } from "@/features/people/BuddyPickerButton";

type Detail = components["schemas"]["NewHireDetail"];

/** หัวหน้ารายละเอียดพนักงานใหม่: ชื่อ ตำแหน่ง หัวหน้า วันเริ่มงาน วันที่เท่าไรของ 119 และ Buddy */
export function NewHireHeader({ newHireId }: { newHireId: string }) {
  const query = useQuery({ queryKey: ["new-hires", newHireId], queryFn: () => api<Detail>(`/new-hires/${newHireId}`) });
  if (query.isPending) return <LoadingState />;
  if (query.isError) return <ErrorState error={query.error} onRetry={() => query.refetch()} />;
  const n = query.data;

  return (
    <Paper variant="outlined" component="section" sx={{ p: 2, my: 2 }}>
      <Typography variant="h5" component="h1">{n.name} <Typography component="span" color="text.secondary">({n.fullName})</Typography></Typography>
      <Typography color="text.secondary">{n.position}</Typography>
      <Box sx={{ display: "grid", gridTemplateColumns: { xs: "1fr", sm: "repeat(2, 1fr)" }, gap: 1, mt: 2 }}>
        <Typography>หัวหน้า: {n.manager.name}</Typography>
        <Typography>
          เริ่มงาน: {thaiDate(n.startDate)} {n.dayNo >= 1 ? `(${probationDay(n.dayNo)})` : ""}
        </Typography>
        <Box sx={{ display: "flex", alignItems: "center", gap: 1, flexWrap: "wrap" }}>
          <Typography>Buddy: {n.buddy?.name ?? "ยังไม่มี"}</Typography>
          <BuddyPickerButton newHireId={n.id} />
        </Box>
      </Box>
      {!n.started && <StartDateEditor detail={n} />}
    </Paper>
  );
}

/** HR เลื่อนวันเริ่มงานได้ก่อนวันเริ่มงานเท่านั้น */
function StartDateEditor({ detail }: { detail: Detail }) {
  const { data: me } = useMe();
  const client = useQueryClient();
  const [date, setDate] = useState("");
  const change = useMutation({
    mutationFn: (startDate: string) => api(`/new-hires/${detail.id}/start-date`, "PATCH", { startDate }),
    onSuccess: () => {
      setDate("");
      return client.invalidateQueries();
    },
  });
  if (me?.role !== "hr") return null;

  return (
    <Box sx={{ display: "flex", gap: 1, alignItems: "center", flexWrap: "wrap", mt: 2 }}>
      <TextField
        type="date"
        size="small"
        label="เลื่อนวันเริ่มงาน"
        value={date || detail.startDate}
        onChange={(e) => setDate(e.target.value)}
        slotProps={{ inputLabel: { shrink: true } }}
      />
      <Button variant="outlined" disabled={!date || date === detail.startDate || change.isPending} onClick={() => change.mutate(date)}>
        บันทึกวันใหม่
      </Button>
      {change.isError && <Alert severity="error" sx={{ py: 0 }}>{change.error.message}</Alert>}
    </Box>
  );
}
