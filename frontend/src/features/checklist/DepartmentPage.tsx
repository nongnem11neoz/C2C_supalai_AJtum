"use client";
import { Alert, Box, Button, Paper, Typography } from "@mui/material";
import { useQuery } from "@tanstack/react-query";
import { api } from "@/lib/api-client";
import { useMe } from "@/lib/session";
import type { components } from "@/lib/api-types";
import { thaiDate } from "@/lib/date";
import { EmptyState } from "@/components/EmptyState";
import { ErrorState } from "@/components/ErrorState";
import { LoadingState } from "@/components/LoadingState";
import { brand } from "@/theme/theme";
import { startByText, TaskButtons, TaskStatus, useTaskActions, WaitingText } from "./taskParts";

type DepartmentTask = components["schemas"]["DepartmentTask"];

/** หน้า /department: งานของฝ่ายตัวเอง เรียงตามวันที่ต้องเริ่ม */
export function DepartmentPage() {
  const query = useQuery({ queryKey: ["department-tasks"], queryFn: () => api<DepartmentTask[]>("/department/tasks") });
  const actions = useTaskActions();
  const { data: me } = useMe();

  return (
    <Box component="section" sx={{ my: 2 }}>
      <Typography variant="h5" component="h1" sx={{ mb: 2 }}>งานของ{me?.departmentName ?? "ฝ่าย"}</Typography>
      {actions.error && <Alert severity="error" sx={{ mb: 2 }}>{actions.error.message}</Alert>}
      {query.isPending ? <LoadingState /> : query.isError ? <ErrorState error={query.error} onRetry={() => query.refetch()} /> :
        query.data.length === 0 ? <EmptyState message="ยังไม่มีงานของฝ่าย" /> : (
          <Box component="ul" sx={{ listStyle: "none", m: 0, p: 0, display: "grid", gap: 1.5 }}>
            {query.data.map(({ newHire, task }) => {
              // HR ขอทางแก้แล้ว แต่ฝ่ายยังไม่ได้จัด ให้เด่นขึ้นมา
              const workaroundWanted = !!task.workaroundRequestedOn && !task.workaroundDoneOn && task.status !== "done";
              return (
                <Paper
                  component="li"
                  key={task.id}
                  variant="outlined"
                  sx={{ p: 2, borderColor: workaroundWanted ? brand.gold : undefined, borderWidth: workaroundWanted ? 2 : 1 }}
                >
                  <Box sx={{ display: "flex", justifyContent: "space-between", gap: 2, flexWrap: "wrap" }}>
                    <Box>
                      <Typography sx={{ fontWeight: 600 }}>{task.name}</Typography>
                      <Typography variant="body2" color="text.secondary">
                        ของ{newHire.name} ({newHire.position}) · เริ่มงาน {thaiDate(newHire.startDate)} · {startByText(task)}
                      </Typography>
                      <WaitingText task={task} />
                    </Box>
                    <Box sx={{ display: "flex", gap: 1, alignItems: "center", flexWrap: "wrap" }}>
                      <TaskStatus task={task} />
                      <TaskButtons task={task} actions={actions} />
                    </Box>
                  </Box>
                  {workaroundWanted && (
                    <Box sx={{ mt: 1.5, display: "flex", gap: 1, alignItems: "center", flexWrap: "wrap" }}>
                      <Typography>HR ขอให้จัด{task.workaroundName}ไว้ก่อน ยังต้องส่งของจริงตามมา</Typography>
                      <Button size="small" variant="contained" disabled={actions.busy} onClick={() => actions.workaround.mutate(task.id)}>
                        จัดให้แล้ว
                      </Button>
                    </Box>
                  )}
                  {task.workaroundDoneOn && task.status !== "done" && (
                    <Typography variant="body2" sx={{ mt: 1 }}>จัด{task.workaroundName}ให้แล้ว ยังต้องส่งของจริงตามมา</Typography>
                  )}
                </Paper>
              );
            })}
          </Box>
        )}
    </Box>
  );
}
