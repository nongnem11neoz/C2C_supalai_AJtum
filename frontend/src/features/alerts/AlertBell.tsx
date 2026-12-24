"use client";
import { useState } from "react";
import { Badge, Box, IconButton, Link as MuiLink, Popover, Typography } from "@mui/material";
import Link from "next/link";
import NotificationsNoneOutlined from "@mui/icons-material/NotificationsNoneOutlined";
import { useMe } from "@/lib/session";
import { useAlerts } from "./alertsApi";
import { AlertRow } from "./AlertRow";

/** กระดิ่งบนหัวเว็บของ HR และหัวหน้า ตัวเลขคือเรื่องที่ยังเปิด กดแล้วเห็นรายการพร้อมปุ่มไปทำ */
export function AlertBell() {
  const [anchor, setAnchor] = useState<HTMLElement | null>(null);
  const q = useAlerts();
  const role = useMe().data?.role;
  const count = q.data?.length ?? 0;
  const close = () => setAnchor(null);

  return (
    <>
      <IconButton
        size="small"
        aria-label={count ? `แจ้งเตือน ${count} เรื่อง` : "แจ้งเตือน ไม่มีเรื่องค้าง"}
        aria-haspopup="dialog"
        onClick={(e) => setAnchor(e.currentTarget)}
      >
        <Badge badgeContent={count} color="error" invisible={count === 0}>
          <NotificationsNoneOutlined fontSize="small" />
        </Badge>
      </IconButton>
      <Popover
        open={!!anchor}
        anchorEl={anchor}
        onClose={close}
        anchorOrigin={{ vertical: "bottom", horizontal: "right" }}
        transformOrigin={{ vertical: "top", horizontal: "right" }}
        slotProps={{ paper: { sx: { width: 400, maxWidth: "calc(100vw - 16px)", maxHeight: "70vh", p: 2 } } }}
      >
        <Typography sx={{ fontWeight: 600, mb: 1 }}>แจ้งเตือน</Typography>
        {q.isPending && <Typography color="text.secondary">กำลังโหลด...</Typography>}
        {q.isError && <Typography color="error.main">{q.error.message}</Typography>}
        {q.data?.length === 0 && <Typography color="text.secondary">ตอนนี้ไม่มีเรื่องค้าง</Typography>}
        {q.data?.map((a, i) => (
          <Box key={a.id} sx={{ py: 1.5, borderTop: i ? 1 : 0, borderColor: "divider" }}>
            <AlertRow alert={a} onAction={close} />
          </Box>
        ))}
        <Box sx={{ mt: 1, textAlign: "right" }}>
          <MuiLink component={Link} href={role === "manager" ? "/manager" : "/hr"} onClick={close} sx={{ fontSize: 14 }}>
            ดูทั้งหมด
          </MuiLink>
        </Box>
      </Popover>
    </>
  );
}
