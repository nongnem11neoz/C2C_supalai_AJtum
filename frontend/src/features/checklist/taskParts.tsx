"use client";
import { Box, Button, Typography } from "@mui/material";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { api } from "@/lib/api-client";
import type { components } from "@/lib/api-types";
import { thaiDate } from "@/lib/date";
import { StateLabel } from "@/components/StateLabel";

export type Task = components["schemas"]["TaskView"];
type Status = components["schemas"]["ItemStatus"];

const statusText: Record<Status, string> = { todo: "ยังไม่เริ่ม", in_progress: "กำลังทำ", done: "เสร็จแล้ว" };

/** สถานะของงานเป็นข้อความเสมอ งานที่เลยกำหนดเริ่มมีป้ายเพิ่ม */
export function TaskStatus({ task }: { task: Task }) {
  return (
    <Box sx={{ display: "flex", gap: 1, alignItems: "center", flexWrap: "wrap" }}>
      <StateLabel state={task.status === "done" ? "ready" : "at_risk"} label={statusText[task.status]} />
      {task.isLate && <StateLabel state="blocked" label="เลยกำหนดเริ่มแล้ว" />}
    </Box>
  );
}

/** สิ่งที่งานนี้ยังรอ ถ้ามี */
export function WaitingText({ task }: { task: Task }) {
  if (task.waiting.length === 0 || task.status === "done") return null;
  return (
    <Typography variant="body2" color="text.secondary">
      รอ{task.waiting.map((w) => w.name).join(" และ ")}ก่อน
    </Typography>
  );
}

export function useTaskActions() {
  const client = useQueryClient();
  const refresh = () => client.invalidateQueries();
  const status = useMutation({
    mutationFn: ({ id, status }: { id: string; status: Status }) => api(`/tasks/${id}/status`, "POST", { status }),
    onSuccess: refresh,
  });
  const workaround = useMutation({ mutationFn: (id: string) => api(`/tasks/${id}/workaround-done`, "POST"), onSuccess: refresh });
  return { status, workaround, error: status.error ?? workaround.error, busy: status.isPending || workaround.isPending };
}

/** ปุ่ม "เริ่มทำ" / "เสร็จแล้ว" / "แก้กลับ" งานที่ยังรออยู่ไม่มีปุ่ม */
export function TaskButtons({ task, actions }: { task: Task; actions: ReturnType<typeof useTaskActions> }) {
  if (!task.canEdit) return null;
  const set = (status: Status) => actions.status.mutate({ id: task.id, status });
  const blocked = task.waiting.length > 0 && task.status !== "done";
  return (
    <Box sx={{ display: "flex", gap: 1, flexWrap: "wrap" }}>
      {!blocked && task.status === "todo" && <Button size="small" variant="outlined" disabled={actions.busy} onClick={() => set("in_progress")}>เริ่มทำ</Button>}
      {!blocked && task.status !== "done" && <Button size="small" variant="contained" disabled={actions.busy} onClick={() => set("done")}>เสร็จแล้ว</Button>}
      {task.status !== "todo" && <Button size="small" disabled={actions.busy} onClick={() => set("todo")}>แก้กลับ</Button>}
    </Box>
  );
}

export const startByText = (task: Task) => `ต้องเริ่มภายใน ${thaiDate(task.startBy)}`;
