"use client";
import { useState } from "react";
import { Box, Button, Link as MuiLink, Typography } from "@mui/material";
import Link from "next/link";
import { usePathname, useRouter } from "next/navigation";
import { thaiDate } from "@/lib/date";
import { StateLabel } from "@/components/StateLabel";
import { BuddyPickerButton } from "@/features/people/BuddyPickerButton";
import { useMe } from "@/lib/session";
import { ResolveDialog } from "./ResolveDialog";
import { typeLabel, type AlertItem } from "./alertsApi";

/**
 * แจ้งเตือน 1 อัน: เกิดอะไร ต้องทำอะไร และปุ่มไปทำ ใช้ทั้งในการ์ดและในรายการใต้กระดิ่ง
 * onAction ให้กระดิ่งปิดรายการก่อนไปทำ
 */
export function AlertRow({ alert, onAction }: { alert: AlertItem; onAction?: () => void }) {
  const role = useMe().data?.role;
  const detailHref = `/${role === "manager" ? "manager" : "hr"}/new-hires/${alert.newHireId}`;

  return (
    <Box sx={{ display: "grid", gap: 0.5, minWidth: 0 }}>
      <Box sx={{ display: "flex", gap: 1, alignItems: "center", flexWrap: "wrap" }}>
        <StateLabel state={alert.type === "no_one_to_ask" ? "blocked" : "at_risk"} label={typeLabel[alert.type]} />
        <Typography color="text.secondary" sx={{ fontSize: 13 }}>แจ้งเมื่อ {thaiDate(alert.createdOn)}</Typography>
      </Box>
      <Typography sx={{ fontWeight: 500, overflowWrap: "anywhere" }}>{alert.title}</Typography>
      <Typography color="text.secondary" sx={{ fontSize: 14, overflowWrap: "anywhere" }}>{alert.suggestion}</Typography>
      <Box sx={{ display: "flex", gap: 1, alignItems: "center", flexWrap: "wrap", mt: 0.5 }}>
        <Action alert={alert} onAction={onAction} />
        <MuiLink component={Link} href={detailHref} onClick={onAction} sx={{ fontSize: 14 }}>
          ดูหน้าของ{alert.newHireName}
        </MuiLink>
      </Box>
    </Box>
  );
}

function Action({ alert, onAction }: { alert: AlertItem; onAction?: () => void }) {
  const [open, setOpen] = useState(false);
  const router = useRouter();
  const pathname = usePathname();

  if (alert.type === "no_buddy") return <BuddyPickerButton newHireId={alert.newHireId} />;
  if (alert.type === "no_one_to_ask")
    return (
      <>
        <Button size="small" variant="contained" onClick={() => setOpen(true)}>ตอบเรื่องนี้</Button>
        {open && <ResolveDialog alert={alert} onClose={() => setOpen(false)} />}
      </>
    );

  const page = `/manager/new-hires/${alert.newHireId}`;
  const goFeedback = () => {
    onAction?.();
    // อยู่หน้าของคนนั้นอยู่แล้ว เปลี่ยน URL อย่างเดียวหน้าไม่เลื่อน จึงเลื่อนไปที่ฟอร์มเอง
    if (pathname === page) {
      window.history.replaceState(null, "", `${page}#feedback`);
      document.getElementById("feedback")?.scrollIntoView({ behavior: "smooth", block: "start" });
    } else router.push(`${page}#feedback`);
  };
  return <Button size="small" variant="contained" onClick={goFeedback}>ให้ฟีดแบ็ก</Button>;
}
