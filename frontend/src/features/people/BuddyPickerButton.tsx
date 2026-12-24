"use client";
import { Button } from "@mui/material";

/** ปุ่มเลือก Buddy ใช้ได้ทุกที่ที่เลือก Buddy ได้ จะทำงานจริงใน Phase 5 */
export function BuddyPickerButton({ newHireId }: { newHireId: string }) {
  return (
    <Button variant="outlined" size="small" disabled data-new-hire-id={newHireId}>
      เลือก Buddy (มาใน Phase 5)
    </Button>
  );
}
