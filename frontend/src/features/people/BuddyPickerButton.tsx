"use client";
import { useState } from "react";
import {
  Alert, Box, Button, Dialog, DialogActions, DialogContent, DialogTitle, FormControlLabel, Radio, RadioGroup, Typography,
} from "@mui/material";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api } from "@/lib/api-client";
import type { components } from "@/lib/api-types";
import { LoadingState } from "@/components/LoadingState";

type Candidate = components["schemas"]["BuddyCandidate"];
type Detail = components["schemas"]["NewHireDetail"];

/**
 * ปุ่มเลือกหรือเปลี่ยน Buddy ใช้ 3 ที่: หน้าซ้อมวันแรก หน้ารายละเอียดของ HR และหน้าหัวหน้า
 * รู้ว่ามี Buddy แล้วหรือยังจากข้อมูลพื้นฐานของพนักงานใหม่ (key เดียวกับ NewHireHeader เพราะเป็น endpoint เดียวกัน)
 */
export function BuddyPickerButton({ newHireId }: { newHireId: string }) {
  const [open, setOpen] = useState(false);
  const detail = useQuery({ queryKey: ["new-hires", newHireId], queryFn: () => api<Detail>(`/new-hires/${newHireId}`) });
  const name = detail.data?.name ?? "";
  const hasBuddy = !!detail.data?.buddy;

  return (
    <>
      <Button variant="outlined" size="small" disabled={!detail.data} onClick={() => setOpen(true)}>
        {hasBuddy ? "เปลี่ยน Buddy" : "เลือก Buddy"}
      </Button>
      {open && <BuddyDialog newHireId={newHireId} name={name} onClose={() => setOpen(false)} />}
    </>
  );
}

/** หน้าต่างเลือก รายชื่อกับปุ่มยืนยันอยู่ชุดเดียวกัน บันทึกไม่ผ่านขึ้นข้อความในหน้าต่างนี้ หน้าหลักไม่เปลี่ยน */
function BuddyDialog({ newHireId, name, onClose }: { newHireId: string; name: string; onClose: () => void }) {
  const client = useQueryClient();
  const candidates = useQuery({
    queryKey: ["new-hires", newHireId, "buddy-candidates"],
    queryFn: () => api<Candidate[]>(`/new-hires/${newHireId}/buddy-candidates`),
  });
  const [chosen, setChosen] = useState<string | null>(null);
  const current = candidates.data?.find((c) => c.isCurrent);
  const selected = chosen ?? current?.userId ?? null;
  const selectedName = candidates.data?.find((c) => c.userId === selected)?.name;
  const save = useMutation({
    mutationFn: (userId: string) => api(`/new-hires/${newHireId}/buddy`, "PUT", { userId }),
    onSuccess: async () => {
      await client.invalidateQueries();
      onClose();
    },
  });

  return (
    <Dialog open onClose={save.isPending ? undefined : onClose} fullWidth maxWidth="sm" aria-labelledby="buddy-dialog-title">
      <DialogTitle id="buddy-dialog-title">{current ? `เปลี่ยน Buddy ของ${name}` : `เลือก Buddy ให้${name}`}</DialogTitle>
      <DialogContent dividers>
        <Typography color="text.secondary" sx={{ fontSize: 13, mb: 1 }}>
          คนในทีมเดียวกันที่ช่วยตอบเรื่องทั่วไป ดูแลพนักงานใหม่ได้พร้อมกันไม่เกิน 2 คน
        </Typography>
        {candidates.isPending && <LoadingState />}
        {candidates.isError && (
          <Alert severity="error" action={<Button color="inherit" size="small" onClick={() => candidates.refetch()}>ลองใหม่</Button>}>
            {candidates.error.message}
          </Alert>
        )}
        {candidates.data?.length === 0 && <Typography>ไม่มีคนในทีมที่เป็น Buddy ได้ ติดต่อ HR</Typography>}
        {candidates.data && candidates.data.length > 0 && (
          <RadioGroup value={selected ?? ""} onChange={(e) => setChosen(e.target.value)} aria-label="คนที่เลือกเป็น Buddy ได้">
            {candidates.data.map((c) => {
              const blocked = c.isFull && !c.isCurrent;
              return (
                <FormControlLabel
                  key={c.userId}
                  value={c.userId}
                  disabled={blocked}
                  control={<Radio />}
                  sx={{ alignItems: "flex-start", py: 0.5, mr: 0, "& .MuiRadio-root": { mt: -0.5 } }}
                  label={
                    <Box>
                      <Typography sx={{ fontWeight: 500 }}>
                        {c.name} {c.isCurrent && <Typography component="span" color="primary.main" sx={{ fontSize: 13 }}>(Buddy ตอนนี้)</Typography>}
                      </Typography>
                      <Typography color="text.secondary" sx={{ fontSize: 13 }}>
                        {c.position} · ทีม{c.teamName} · ดูแลอยู่ {c.activeCount} คน
                      </Typography>
                      {blocked && <Typography color="error.main" sx={{ fontSize: 13 }}>ดูแลครบ 2 คนแล้ว เลือกไม่ได้</Typography>}
                    </Box>
                  }
                />
              );
            })}
          </RadioGroup>
        )}
        {save.isError && <Alert severity="error" sx={{ mt: 1.5 }}>{save.error.message}</Alert>}
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose} disabled={save.isPending}>ยกเลิก</Button>
        <Button
          variant="contained"
          disabled={!selected || selected === current?.userId || save.isPending}
          onClick={() => selected && save.mutate(selected)}
        >
          {save.isPending ? "กำลังบันทึก..." : selectedName && selected !== current?.userId ? `ให้${selectedName}เป็น Buddy ของ${name}` : current && selected === current.userId ? `${current.name}เป็น Buddy อยู่แล้ว` : "เลือกคนก่อน"}
        </Button>
      </DialogActions>
    </Dialog>
  );
}
