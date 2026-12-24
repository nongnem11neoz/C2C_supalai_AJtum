"use client";
import { Alert, Box, Paper, Typography } from "@mui/material";
import { useQuery } from "@tanstack/react-query";
import { api } from "@/lib/api-client";
import type { components } from "@/lib/api-types";
import { ErrorState } from "@/components/ErrorState";
import { LoadingState } from "@/components/LoadingState";
import { startByText, TaskButtons, TaskStatus, useTaskActions, WaitingText } from "./taskParts";

type TaskGroup = components["schemas"]["TaskGroup"];

/** งานเตรียมของของพนักงานใหม่ 1 คน แยกตามฝ่าย HR กดได้เฉพาะงานของฝ่าย HR งานอื่นดูอย่างเดียว */
export function TaskList({ newHireId }: { newHireId: string }) {
  const query = useQuery({ queryKey: ["new-hires", newHireId, "tasks"], queryFn: () => api<TaskGroup[]>(`/new-hires/${newHireId}/tasks`) });
  const actions = useTaskActions();

  return (
    <Box component="section" sx={{ my: 3 }}>
      <Typography variant="h6" component="h2" sx={{ mb: 1 }}>งานเตรียมของ</Typography>
      {actions.error && <Alert severity="error" sx={{ mb: 2 }}>{actions.error.message}</Alert>}
      {query.isPending ? <LoadingState /> : query.isError ? <ErrorState error={query.error} onRetry={() => query.refetch()} /> : (
        <Box sx={{ display: "grid", gap: 2, gridTemplateColumns: { xs: "1fr", md: "repeat(2, 1fr)" } }}>
          {query.data.map((g) => {
            const done = g.tasks.filter((t) => t.status === "done").length;
            return (
              <Paper key={g.departmentCode ?? "manager"} variant="outlined" sx={{ p: 2 }}>
                <Typography sx={{ fontWeight: 600, mb: 1 }}>{g.departmentName} · เสร็จ {done} จาก {g.tasks.length}</Typography>
                <Box component="ul" sx={{ listStyle: "none", m: 0, p: 0, display: "grid", gap: 1.5 }}>
                  {g.tasks.map((t) => (
                    <li key={t.id}>
                      <Typography>{t.name}</Typography>
                      <Typography variant="body2" color="text.secondary">
                        {startByText(t)}{t.isAuto ? " · ระบบเปลี่ยนให้เองเมื่อหัวหน้าทำ" : ""}
                      </Typography>
                      <WaitingText task={t} />
                      <Box sx={{ display: "flex", gap: 1, alignItems: "center", flexWrap: "wrap", mt: 0.5 }}>
                        <TaskStatus task={t} />
                        <TaskButtons task={t} actions={actions} />
                      </Box>
                    </li>
                  ))}
                </Box>
              </Paper>
            );
          })}
        </Box>
      )}
    </Box>
  );
}
