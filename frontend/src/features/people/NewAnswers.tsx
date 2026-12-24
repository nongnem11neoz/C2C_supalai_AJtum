"use client";
import { useState } from "react";
import { Alert, Badge, Box, Button, IconButton, Popover, Typography } from "@mui/material";
import NotificationsNoneOutlined from "@mui/icons-material/NotificationsNoneOutlined";
import { usePathname, useRouter } from "next/navigation";
import { goToTopic, unreadAnswers, usePeople } from "./peopleApi";

/**
 * กระดิ่งของพนักงานใหม่: ตัวเลขคือคำตอบของ HR ที่ยังไม่ได้อ่าน ใช้ข้อมูล /me/people (key เดียวกับหน้านั้น)
 * ไม่เรียก /alerts เพราะพนักงานใหม่ต้องได้ 403 ที่นั่น
 */
export function AnswerBell() {
  const [anchor, setAnchor] = useState<HTMLElement | null>(null);
  const unread = unreadAnswers(usePeople().data);
  const go = useGoToTopic();
  const close = () => setAnchor(null);

  return (
    <>
      <IconButton size="small" aria-label={unread.length ? `คำตอบใหม่ ${unread.length} เรื่อง` : "แจ้งเตือน ไม่มีเรื่องใหม่"}
        aria-haspopup="dialog" onClick={(e) => setAnchor(e.currentTarget)}>
        <Badge badgeContent={unread.length} color="error" invisible={unread.length === 0}>
          <NotificationsNoneOutlined fontSize="small" />
        </Badge>
      </IconButton>
      <Popover open={!!anchor} anchorEl={anchor} onClose={close}
        anchorOrigin={{ vertical: "bottom", horizontal: "right" }} transformOrigin={{ vertical: "top", horizontal: "right" }}
        slotProps={{ paper: { sx: { width: 360, maxWidth: "calc(100vw - 16px)", p: 2 } } }}>
        <Typography sx={{ fontWeight: 600, mb: 1 }}>แจ้งเตือน</Typography>
        {unread.length === 0 && <Typography color="text.secondary">ตอนนี้ไม่มีเรื่องใหม่</Typography>}
        {unread.map((u, i) => (
          <Box key={u.askId} sx={{ py: 1, borderTop: i ? 1 : 0, borderColor: "divider" }}>
            <Typography sx={{ overflowWrap: "anywhere", mb: 0.5 }}>HR ตอบเรื่อง &quot;{u.title}&quot; แล้ว</Typography>
            <Button size="small" variant="contained" onClick={() => { close(); go(u.topicId); }}>ดูคำตอบ</Button>
          </Box>
        ))}
      </Popover>
    </>
  );
}

/** แถบบนสุดของหน้าแรก /me ไม่มีคำตอบใหม่ไม่แสดง */
export function NewAnswersBanner() {
  const unread = unreadAnswers(usePeople().data);
  const go = useGoToTopic();
  if (unread.length === 0) return null;
  return (
    <Alert severity="info" sx={{ mb: 2, "& .MuiAlert-message": { width: "100%" } }}>
      {unread.map((u) => (
        <Box key={u.askId} sx={{ display: "flex", gap: 1, alignItems: "center", flexWrap: "wrap", py: 0.25 }}>
          <Typography sx={{ overflowWrap: "anywhere", flex: "1 1 180px" }}>HR ตอบเรื่อง &quot;{u.title}&quot; แล้ว</Typography>
          <Button size="small" variant="outlined" onClick={() => go(u.topicId)}>ดูคำตอบ</Button>
        </Box>
      ))}
    </Alert>
  );
}

function useGoToTopic() {
  const router = useRouter();
  const pathname = usePathname();
  return (topicId: string) => goToTopic(topicId, pathname, router.push);
}
