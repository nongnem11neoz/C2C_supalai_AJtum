"use client";
import { useState } from "react";
import Link from "next/link";
import {
  Alert, Box, Button, Dialog, DialogActions, DialogContent, DialogTitle, Link as MuiLink, Paper, Table, TableBody,
  TableCell, TableContainer, TableHead, TableRow, Typography,
} from "@mui/material";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api } from "@/lib/api-client";
import type { components } from "@/lib/api-types";
import { probationDay, thaiDate } from "@/lib/date";
import { EmptyState } from "@/components/EmptyState";
import { ErrorState } from "@/components/ErrorState";
import { LoadingState } from "@/components/LoadingState";
import { StateLabel } from "@/components/StateLabel";

type NewHireRow = components["schemas"]["NewHireRow"];
type InboxItem = components["schemas"]["InboxItemResponse"];
type Preview = components["schemas"]["InboxPreviewResponse"];

/** หน้า /hr: ตารางพนักงานใหม่ และคนที่ Manpower ส่งมา */
export function HrOverview() {
  return (
    <>
      <NewHireTable />
      <Inbox />
    </>
  );
}

function NewHireTable() {
  const query = useQuery({ queryKey: ["new-hires"], queryFn: () => api<NewHireRow[]>("/new-hires") });
  return (
    <Box component="section" sx={{ my: 3 }}>
      <Typography variant="h6" component="h2" sx={{ mb: 1 }}>พนักงานใหม่</Typography>
      {query.isPending ? <LoadingState /> : query.isError ? <ErrorState error={query.error} onRetry={() => query.refetch()} /> :
        query.data.length === 0 ? <EmptyState message="ยังไม่มีพนักงานใหม่" /> : (
          <TableContainer component={Paper} variant="outlined">
            <Table size="small">
              <TableHead>
                <TableRow>
                  <TableCell>ชื่อ</TableCell>
                  <TableCell>ตำแหน่ง</TableCell>
                  <TableCell>เริ่มงาน</TableCell>
                  <TableCell>วันแรก</TableCell>
                  <TableCell>Buddy</TableCell>
                  <TableCell>ฟีดแบ็กล่าสุด</TableCell>
                  <TableCell />
                </TableRow>
              </TableHead>
              <TableBody>
                {query.data.map((n) => (
                  <TableRow key={n.id}>
                    <TableCell>
                      <MuiLink component={Link} href={`/hr/new-hires/${n.id}`}>{n.name}</MuiLink>
                      <Typography variant="body2" color="text.secondary">{n.fullName}</Typography>
                    </TableCell>
                    <TableCell>{n.position}</TableCell>
                    <TableCell>{n.dayNo >= 1 ? probationDay(n.dayNo) : thaiDate(n.startDate)}</TableCell>
                    <TableCell><DayOneCell row={n} /></TableCell>
                    <TableCell>{n.buddy?.name ?? "ยังไม่มี"}</TableCell>
                    <TableCell>
                      {n.latestFeedback
                        ? `รอบ ${n.latestFeedback.periodNo}: ${n.latestFeedback.verdict === "on_track" ? "ไปได้ดี" : "ควรปรับ"}`
                        : "ยังไม่มี"}
                    </TableCell>
                    <TableCell>
                      {n.dayNo < 1 && (
                        <Button component={Link} href={`/hr/new-hires/${n.id}/day-one`} size="small" variant="outlined">
                          ซ้อมวันแรก
                        </Button>
                      )}
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </TableContainer>
        )}
    </Box>
  );
}

/** ผลซ้อมวันแรกแบบสั้น เริ่มงานแล้วเขียนว่า "เริ่มงานแล้ว" (decisions Phase 10 ข้อ 7) */
function DayOneCell({ row }: { row: NewHireRow }) {
  const brief = row.dayOne;
  if (row.dayNo >= 1 || brief?.started) return <Typography variant="body2" color="text.secondary">เริ่มงานแล้ว</Typography>;
  if (!brief) return null;
  if (brief.blockedSlots > 0) return <StateLabel state="blocked" label={`จะติด ${brief.blockedSlots} ช่วง`} />;
  if (brief.atRiskSlots > 0) return <StateLabel state="at_risk" label="ยังมีงานค้าง แต่ทัน" />;
  return <StateLabel state="ready" />;
}

function Inbox() {
  const query = useQuery({ queryKey: ["hr-inbox"], queryFn: () => api<InboxItem[]>("/hr/inbox") });
  const [previewId, setPreviewId] = useState<string | null>(null);
  return (
    <Box component="section" sx={{ my: 3 }}>
      <Typography variant="h6" component="h2" sx={{ mb: 1 }}>คนใหม่ที่ Manpower ส่งมา</Typography>
      {query.isPending ? <LoadingState /> : query.isError ? <ErrorState error={query.error} onRetry={() => query.refetch()} /> :
        query.data.length === 0 ? <EmptyState message="ไม่มีคนใหม่รอรับ" /> : (
          <TableContainer component={Paper} variant="outlined">
            <Table size="small">
              <TableHead>
                <TableRow>
                  <TableCell>ชื่อ</TableCell>
                  <TableCell>ตำแหน่ง</TableCell>
                  <TableCell>หัวหน้า</TableCell>
                  <TableCell>เริ่มงาน</TableCell>
                  <TableCell>ได้รับเมื่อ</TableCell>
                  <TableCell />
                </TableRow>
              </TableHead>
              <TableBody>
                {query.data.map((i) => (
                  <TableRow key={i.id}>
                    <TableCell>{i.fullName}<Typography variant="body2" color="text.secondary">{i.requestNo}</Typography></TableCell>
                    <TableCell>{i.position}</TableCell>
                    <TableCell>{i.managerName}</TableCell>
                    <TableCell>{thaiDate(i.startDate)}</TableCell>
                    <TableCell>{thaiDate(i.receivedOn)}</TableCell>
                    <TableCell>
                      <Button size="small" variant="contained" onClick={() => setPreviewId(i.id)}>รับและแตกงาน</Button>
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </TableContainer>
        )}
      {previewId && <AcceptDialog inboxId={previewId} onClose={() => setPreviewId(null)} />}
    </Box>
  );
}

/** ดูงานที่จะแตกแยกตามฝ่ายก่อน แล้วค่อยกดยืนยัน */
function AcceptDialog({ inboxId, onClose }: { inboxId: string; onClose: () => void }) {
  const client = useQueryClient();
  const preview = useQuery({ queryKey: ["hr-inbox", inboxId, "preview"], queryFn: () => api<Preview>(`/hr/inbox/${inboxId}/preview`) });
  const accept = useMutation({
    mutationFn: () => api(`/hr/inbox/${inboxId}/accept`, "POST"),
    onSuccess: async () => {
      await client.invalidateQueries();
      onClose();
    },
  });
  const total = preview.data?.groups.reduce((sum, g) => sum + g.tasks.length, 0) ?? 0;

  return (
    <Dialog open onClose={onClose} fullWidth maxWidth="sm">
      <DialogTitle>{preview.data ? `รับ ${preview.data.fullName} เข้าระบบ` : "รับและแตกงาน"}</DialogTitle>
      <DialogContent>
        {preview.isPending ? <LoadingState /> : preview.isError ? <ErrorState error={preview.error} onRetry={() => preview.refetch()} /> : (
          <>
            <Typography sx={{ mb: 2 }}>
              เริ่มงาน {thaiDate(preview.data.startDate)} ระบบจะสร้างงาน {total} งาน ส่งให้แต่ละฝ่าย
            </Typography>
            {preview.data.groups.map((g) => (
              <Box key={g.departmentCode ?? "manager"} sx={{ mb: 2 }}>
                <Typography sx={{ fontWeight: 600 }}>{g.departmentName} ({g.tasks.length})</Typography>
                <Box component="ul" sx={{ m: 0, pl: 3 }}>
                  {g.tasks.map((t) => (
                    <li key={t.code}>
                      {t.name} · ต้องเริ่มภายใน {thaiDate(t.startBy)}
                      {t.isLate && <> <StateLabel state="blocked" label="เลยกำหนดเริ่มแล้ว" /></>}
                    </li>
                  ))}
                </Box>
              </Box>
            ))}
          </>
        )}
        {accept.isError && <Alert severity="error">{accept.error.message}</Alert>}
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>ยกเลิก</Button>
        <Button variant="contained" disabled={!preview.data || accept.isPending} onClick={() => accept.mutate()}>
          ยืนยันรับเข้าระบบ
        </Button>
      </DialogActions>
    </Dialog>
  );
}
