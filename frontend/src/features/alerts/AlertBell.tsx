"use client";
import { IconButton, Tooltip } from "@mui/material";
import NotificationsNoneOutlined from "@mui/icons-material/NotificationsNoneOutlined";

/** กระดิ่งบนหัวเว็บของ HR และหัวหน้า จำนวนแจ้งเตือนจะมาใน Phase 6 */
export function AlertBell() {
  return (
    <Tooltip title="แจ้งเตือน (มาใน Phase 6)">
      <span>
        <IconButton size="small" disabled aria-label="แจ้งเตือน">
          <NotificationsNoneOutlined fontSize="small" />
        </IconButton>
      </span>
    </Tooltip>
  );
}
