"use client";
import { Alert, Box, Button, Paper, Typography } from "@mui/material";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api } from "@/lib/api-client";
import type { components } from "@/lib/api-types";
import { thaiDate } from "@/lib/date";
import { ErrorState } from "@/components/ErrorState";
import { LoadingState } from "@/components/LoadingState";
import { StateLabel } from "@/components/StateLabel";

type DocumentView = components["schemas"]["DocumentView"];

/** หน้า /me/documents: เอกสาร 8 รายการ กดว่าส่งแล้ว ต้นแบบนี้ไม่รับไฟล์จริง */
export function DocumentsPage() {
  const client = useQueryClient();
  const query = useQuery({ queryKey: ["me-documents"], queryFn: () => api<DocumentView[]>("/me/documents") });
  const set = useMutation({
    mutationFn: ({ code, submitted }: { code: string; submitted: boolean }) => api(`/me/documents/${code}`, "PUT", { submitted }),
    onSuccess: () => client.invalidateQueries(),
  });

  return (
    <Box component="section" sx={{ my: 2 }}>
      <Typography variant="h5" component="h1">เอกสารที่ต้องส่ง</Typography>
      <Typography color="text.secondary" sx={{ mb: 2 }}>ต้นแบบนี้ไม่รับไฟล์จริง กด "ฉันส่งแล้ว" เมื่อส่งให้ HR เรียบร้อย</Typography>
      {set.isError && <Alert severity="error" sx={{ mb: 2 }}>{set.error.message}</Alert>}
      {query.isPending ? <LoadingState /> : query.isError ? <ErrorState error={query.error} onRetry={() => query.refetch()} /> : (
        <Box component="ul" sx={{ listStyle: "none", m: 0, p: 0, display: "grid", gap: 1 }}>
          {query.data.map((d) => (
            <Paper component="li" key={d.code} variant="outlined" sx={{ p: 1.5, display: "flex", justifyContent: "space-between", alignItems: "center", gap: 2, flexWrap: "wrap" }}>
              <Box>
                <Typography>{d.name}</Typography>
                {d.submittedOn
                  ? <StateLabel state="ready" label={`ส่งแล้ว ${thaiDate(d.submittedOn)}`} />
                  : <StateLabel state={d.remindedOn ? "blocked" : "at_risk"} label={d.remindedOn ? `HR เตือนเมื่อ ${thaiDate(d.remindedOn)}` : "ยังไม่ได้ส่ง"} />}
              </Box>
              {d.submittedOn ? (
                <Button
                  size="small"
                  disabled={set.isPending || d.inUse}
                  onClick={() => set.mutate({ code: d.code, submitted: false })}
                >
                  {d.inUse ? "ฝ่ายเริ่มใช้แล้ว ยกเลิกไม่ได้" : "ยกเลิก"}
                </Button>
              ) : (
                <Button size="small" variant="contained" disabled={set.isPending} onClick={() => set.mutate({ code: d.code, submitted: true })}>
                  ฉันส่งแล้ว
                </Button>
              )}
            </Paper>
          ))}
        </Box>
      )}
    </Box>
  );
}
