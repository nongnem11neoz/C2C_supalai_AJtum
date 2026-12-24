"use client";
import { useEffect, useState } from "react";
import { Box, Button, Dialog, DialogActions, DialogContent, DialogTitle, MenuItem, TextField, Typography } from "@mui/material";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { usePathname } from "next/navigation";
import { api } from "@/lib/api-client";
import { thaiDate } from "@/lib/date";
import { useMe, useMockLogin, type Me, type MockUserGroup } from "@/lib/session";
import { brand } from "@/theme/theme";

// วันสำคัญของปาล์มที่ใช้บ่อยตอนเดโม
const jumps = [
  { date: "2027-01-18", label: "18 ม.ค. วันแรก" },
  { date: "2027-01-22", label: "22 ม.ค. ศุกร์แรก" },
  { date: "2027-01-25", label: "25 ม.ค. จันทร์ถัดไป" },
  { date: "2027-02-15", label: "15 ก.พ. ครบเดือนแรก" },
];

const barButton = {
  color: brand.demoText,
  borderColor: "rgba(239,230,214,0.4)",
  py: 0.25,
  fontSize: 13,
  // สีปิดใช้งานแบบปกติของ MUI จางจนอ่านไม่ออกบนพื้นเข้ม
  "&.Mui-disabled": { color: "rgba(239,230,214,0.5)", borderColor: "rgba(239,230,214,0.2)" },
} as const;

/** แถบเครื่องมือเดโม แสดงเฉพาะโหมดเดโม กด Shift+D เพื่อซ่อนหรือแสดง (ใช้ตอนอัดวิดีโอ) */
export function DemoBar() {
  const { data: me } = useMe();
  const [hidden, setHidden] = useState(false);

  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
      const typing = e.target instanceof HTMLElement && ["INPUT", "TEXTAREA", "SELECT"].includes(e.target.tagName);
      if (e.shiftKey && e.key.toLowerCase() === "d" && !typing) setHidden((h) => !h);
    };
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, []);

  if (!me?.demoEnabled || hidden) return null;
  return <DemoTools me={me} />;
}

function DemoTools({ me }: { me: Me }) {
  const client = useQueryClient();
  const [confirmReset, setConfirmReset] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [pickedDate, setPickedDate] = useState("");

  const onDone = {
    onSuccess: () => {
      setError(null);
      return client.invalidateQueries();
    },
    onError: (e: Error) => setError(e.message),
  };
  const advance = useMutation({ mutationFn: (date: string) => api("/demo/advance", "POST", { date }), ...onDone });
  const reset = useMutation({ mutationFn: () => api("/demo/reset", "POST"), ...onDone });
  const finish = useMutation({ mutationFn: (newHireId: string) => api("/demo/finish-preparation", "POST", { newHireId }), ...onDone });
  const busy = advance.isPending || reset.isPending || finish.isPending;
  // เตรียมของให้คนที่เปิดหน้าอยู่ ถ้าเป็นพนักงานใหม่ล็อกอินอยู่ก็เตรียมให้ตัวเอง
  const pathname = usePathname();
  const finishTarget = pathname.match(/\/new-hires\/([0-9a-f-]{36})/)?.[1] ?? me.newHireId ?? null;

  return (
    <Box
      component="aside"
      aria-label="เครื่องมือเดโม"
      sx={{ bgcolor: brand.demoBar, color: brand.demoText, px: 2, py: 1, display: "flex", flexWrap: "wrap", alignItems: "center", gap: 1 }}
    >
      <Typography sx={{ fontSize: 13, fontWeight: 600, mr: 1 }}>วันนี้ของระบบ: {thaiDate(me.today)}</Typography>
      {jumps.map((j) => (
        <Button key={j.date} variant="outlined" size="small" sx={barButton} disabled={busy || j.date <= me.today} onClick={() => advance.mutate(j.date)}>
          {j.label}
        </Button>
      ))}
      {/* กดปุ่มก่อนค่อยเลื่อน เพราะระหว่างพิมพ์ปี ช่องวันที่จะส่งค่าที่ยังพิมพ์ไม่จบมา */}
      <TextField
        type="date"
        size="small"
        aria-label="เลือกวันเอง"
        value={pickedDate || me.today}
        disabled={busy}
        onChange={(e) => setPickedDate(e.target.value)}
        slotProps={{ htmlInput: { min: me.today } }}
        sx={{ "& input": { color: brand.demoText, py: 0.5, fontSize: 13, colorScheme: "dark" } }}
      />
      <Button
        variant="outlined"
        size="small"
        sx={barButton}
        disabled={busy || !pickedDate || pickedDate === me.today}
        onClick={() => advance.mutate(pickedDate, { onSuccess: () => setPickedDate("") })}
      >
        ไปวันที่เลือก
      </Button>
      {/* ขึ้นเฉพาะหน้าที่กดได้ (หน้าของพนักงานใหม่คนหนึ่ง หรือพนักงานใหม่ล็อกอินอยู่) decisions Phase 10 ข้อ 10 */}
      {finishTarget && (
        <Button variant="outlined" size="small" sx={barButton} disabled={busy} onClick={() => finish.mutate(finishTarget)}>
          เตรียมของให้เสร็จทั้งหมด
        </Button>
      )}
      <Button variant="outlined" size="small" sx={barButton} disabled={busy} onClick={() => setConfirmReset(true)}>
        เริ่มเดโมใหม่
      </Button>
      <SwitchUser currentId={me.id} />
      {error && <Typography role="alert" sx={{ fontSize: 13, color: "#ffb4a8" }}>{error}</Typography>}

      <Dialog open={confirmReset} onClose={() => setConfirmReset(false)}>
        <DialogTitle>เริ่มเดโมใหม่</DialogTitle>
        <DialogContent>
          <Typography>ข้อมูลทั้งหมดจะกลับไปเป็นแบบตั้งต้น และวันของระบบกลับเป็นพุธ 13 ม.ค. 2570</Typography>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setConfirmReset(false)}>ยกเลิก</Button>
          <Button
            variant="contained"
            disabled={reset.isPending}
            onClick={() => reset.mutate(undefined, { onSettled: () => setConfirmReset(false) })}
          >
            เริ่มใหม่
          </Button>
        </DialogActions>
      </Dialog>
    </Box>
  );
}

function SwitchUser({ currentId }: { currentId: string }) {
  const { data: groups } = useQuery({ queryKey: ["mock-users"], queryFn: () => api<MockUserGroup[]>("/auth/mock-users") });
  const login = useMockLogin();
  // ข้อความบอกฝ่ายหรือทีมมาจาก API (เช่น "ก้อง (ฝ่าย IT)") ไม่เขียนชื่อคนตายตัวในหน้าเว็บ
  const users = groups?.flatMap((g) => g.users.map((u) => ({ ...u, role: g.role }))) ?? [];

  return (
    <TextField
      select
      size="small"
      label="สลับผู้ใช้"
      value={users.some((u) => u.id === currentId) ? currentId : ""}
      disabled={login.isPending || users.length === 0}
      onChange={(e) => {
        const user = users.find((u) => u.id === e.target.value);
        if (user && user.id !== currentId) login.mutate({ userId: user.id, role: user.role });
      }}
      sx={{
        minWidth: 160,
        "& .MuiInputBase-root": { color: brand.demoText, fontSize: 13 },
        "& .MuiInputLabel-root": { color: brand.demoText },
        "& .MuiOutlinedInput-notchedOutline": { borderColor: "rgba(239,230,214,0.4)" },
        "& .MuiSvgIcon-root": { color: brand.demoText },
      }}
    >
      {users.map((u) => (
        <MenuItem key={u.id} value={u.id}>
          {u.label}
        </MenuItem>
      ))}
    </TextField>
  );
}
