"use client";
import { forwardRef, useState } from "react";
import { useQueryClient } from "@tanstack/react-query";
import {
  Alert, Box, Button, Dialog, DialogActions, DialogContent, DialogTitle, Paper, Typography, useMediaQuery,
} from "@mui/material";
import { thaiDate } from "@/lib/date";
import { PrizeWheel, segmentColor } from "./PrizeWheel";
import { useSpin, type Missions, type Segment, type SpinResult } from "./missionsApi";

const HOW_TO = "นำรหัสนี้ไปแสดงกับ HR เพื่อรับของ คูปองเก็บไว้ในหน้านี้ที่ \"คูปองของคุณ\"";

/** มุมถัดไป ปัดมุมเดิมขึ้นเป็นรอบเต็มแล้วบวก 5 รอบลบ stopAngle วงล้อจึงหมุนไปข้างหน้าเสมอและหยุดให้ลูกศรชี้ stopAngle */
export function nextRotation(current: number, stopAngle: number) {
  return Math.ceil(current / 360) * 360 + 360 * 5 - stopAngle;
}

/**
 * วงล้อ รายการโอกาส และคูปองของตัวเอง สุ่มที่ API ที่นี่แค่หมุนให้ตรงผล
 * ระหว่างหมุนวาดช่องจาก segments ที่ได้จากการหมุน (ก่อนหักของ) และโหลดข้อมูลใหม่หลังวงล้อหยุดเท่านั้น
 */
export const WheelSection = forwardRef<HTMLButtonElement, { data: Missions; nextHint: string | null }>(function WheelSection({ data, nextHint }, spinRef) {
  const client = useQueryClient();
  const spin = useSpin();
  const reduced = useMediaQuery("(prefers-reduced-motion: reduce)", { noSsr: true });
  const [rotation, setRotation] = useState(0);
  const [spinning, setSpinning] = useState(false);
  const [frozen, setFrozen] = useState<Segment[] | null>(null);
  const [result, setResult] = useState<SpinResult | null>(null);
  const [open, setOpen] = useState(false);

  const segments = frozen ?? data.segments;
  const busy = spinning || spin.isPending;

  const onSpin = () => {
    spin.mutate(undefined, {
      onSuccess: (r) => {
        setFrozen(r.segments);
        setRotation((cur) => nextRotation(cur, r.stopAngle));
        setSpinning(true);
        setResult(r);
      },
      // ไม่มีตั๋วหรือของหมด (อาจมีคนหยิบชิ้นสุดท้ายไปก่อน) โหลดใหม่ให้เห็นสถานะจริง ข้อความอยู่ใต้ปุ่ม
      onError: () => client.invalidateQueries({ queryKey: ["me-missions"] }),
    });
  };

  const onSettled = () => {
    setSpinning(false);
    setOpen(true);
    void client.invalidateQueries({ queryKey: ["me-missions"] });
  };

  const onClose = () => {
    setOpen(false);
    setFrozen(null);
  };

  const live = spinning ? "กำลังหมุนวงล้อ" : result && open ? `คุณได้ ${result.prizeName} รหัสรับของ ${result.couponCode} ${HOW_TO}` : "";

  return (
    <Box component="section" id="wheel" aria-labelledby="wheel-title" sx={{ mb: 3, scrollMarginTop: 16 }}>
      <Typography id="wheel-title" component="h2" variant="h6" sx={{ fontWeight: 600, mb: 1 }}>วงล้อของรางวัล</Typography>
      <Paper variant="outlined" sx={{ p: 2, position: "relative" }}>
        {segments.length === 0 ? (
          // บอกว่าตั๋วยังอยู่เฉพาะตอนมีตั๋วจริง (decisions Phase 10 ข้อ 2)
          <Typography>{data.ticketsLeft > 0 ? "ของรางวัลหมดแล้ว ตั๋วของคุณยังอยู่ รอ HR เติมของ" : "ของรางวัลหมดแล้ว รอ HR เติมของ"}</Typography>
        ) : (
          <Box sx={{ display: "flex", flexWrap: "wrap", gap: 3, alignItems: "center" }}>
            <Box sx={{ flex: "1 1 220px", maxWidth: 280, mx: "auto" }}>
              <PrizeWheel segments={segments} rotation={rotation} spinning={spinning} reduced={reduced} onSettled={onSettled} />
            </Box>
            <Odds segments={segments} />
          </Box>
        )}

        <Box sx={{ mt: 2 }}>
          {(data.ticketsLeft > 0 || busy) && segments.length > 0 ? (
            <Button ref={spinRef} variant="contained" onClick={onSpin} disabled={busy}>
              {busy ? "กำลังหมุน…" : "หมุน (ใช้ตั๋ว 1 ใบ)"}
            </Button>
          ) : data.ticketsLeft === 0 ? (
            <>
              {/* เคยหมุนแล้ว (มีคูปอง) แปลว่าตั๋วถูกใช้หมด ไม่ใช่ยังไม่เคยมี */}
              <Typography>{data.coupons.length > 0 ? "ตั๋วหมดแล้ว" : "ยังไม่มีตั๋ว"} ส่งภารกิจ 1 อย่างได้ตั๋ว 1 ใบ</Typography>
              {nextHint && <Typography color="text.secondary" sx={{ fontSize: 13 }}>{nextHint}</Typography>}
            </>
          ) : null}
          {spin.isError && <Alert severity="warning" sx={{ mt: 1.5 }}>{spin.error.message}</Alert>}
        </Box>
        <Box aria-live="polite" sx={visuallyHidden}>{live}</Box>
      </Paper>

      <Coupons coupons={data.coupons} />

      <Dialog open={open && result !== null} onClose={onClose} aria-labelledby="spin-result-title" fullWidth maxWidth="xs">
        {result && (
          <>
            <DialogTitle id="spin-result-title">คุณได้ {result.prizeName}</DialogTitle>
            <DialogContent>
              <Typography color="text.secondary" sx={{ fontSize: 13 }}>รหัสรับของ</Typography>
              <Typography sx={{ fontSize: 26, fontWeight: 600, letterSpacing: 2, fontFamily: "ui-monospace, Consolas, monospace", my: 0.5 }}>
                {result.couponCode}
              </Typography>
              <Typography>{HOW_TO}</Typography>
              <Typography color="text.secondary" sx={{ fontSize: 13, mt: 1 }}>เหลือตั๋ว {result.ticketsLeft} ใบ</Typography>
            </DialogContent>
            <DialogActions>
              <Button onClick={onClose} variant="contained">ปิด</Button>
            </DialogActions>
          </>
        )}
      </Dialog>
    </Box>
  );
});

const visuallyHidden = {
  position: "absolute", width: "1px", height: "1px", padding: 0, margin: "-1px", overflow: "hidden", clip: "rect(0 0 0 0)", whiteSpace: "nowrap", border: 0,
} as const;

/** โอกาสเป็นตัวหนังสือ เลขตรงกับเลขในช่องของวงล้อ */
function Odds({ segments }: { segments: Segment[] }) {
  const total = segments.reduce((sum, s) => sum + s.stock, 0);
  return (
    <Box sx={{ flex: "1 1 240px", minWidth: 0 }}>
      <Typography sx={{ fontWeight: 600, mb: 0.5 }}>โอกาสที่จะได้</Typography>
      <Box component="ol" sx={{ listStyle: "none", m: 0, p: 0, display: "grid", gap: 0.75 }}>
        {segments.map((s, i) => {
          const c = segmentColor(i, segments.length);
          return (
            <Box component="li" key={s.prizeId} sx={{ display: "flex", gap: 1, alignItems: "flex-start" }}>
              <Box
                aria-hidden
                sx={{
                  flexShrink: 0, width: 24, height: 24, borderRadius: "50%", bgcolor: c.fill, color: c.text, border: "1px solid #5c4612",
                  display: "grid", placeItems: "center", fontSize: 13, fontWeight: 600, mt: 0.25,
                }}
              >
                {s.no}
              </Box>
              <Box sx={{ minWidth: 0 }}>
                <Typography sx={{ fontWeight: 500, overflowWrap: "anywhere" }}>
                  <Box component="span" sx={visuallyHidden}>ช่อง {s.no} </Box>{s.name}
                </Typography>
                <Typography color="text.secondary" sx={{ fontSize: 13 }}>
                  เหลือ {s.stock} ชิ้น · โอกาส {s.stock} จาก {total} ({Math.round((s.stock / total) * 100)}%)
                </Typography>
              </Box>
            </Box>
          );
        })}
      </Box>
    </Box>
  );
}

function Coupons({ coupons }: { coupons: Missions["coupons"] }) {
  if (coupons.length === 0) return null;
  return (
    <Box sx={{ mt: 2 }}>
      <Typography component="h3" sx={{ fontSize: 17, fontWeight: 600, mb: 1 }}>คูปองของคุณ</Typography>
      <Paper variant="outlined" component="ul" sx={{ listStyle: "none", m: 0, px: 2, py: 0.5 }}>
        {coupons.map((c) => (
          <Box
            component="li" key={c.code}
            sx={{ py: 1.25, borderTop: 1, borderColor: "divider", "&:first-of-type": { borderTop: 0 }, display: "flex", flexWrap: "wrap", justifyContent: "space-between", gap: 1 }}
          >
            <Box>
              <Typography sx={{ fontWeight: 500 }}>{c.prizeName}</Typography>
              <Typography sx={{ fontFamily: "ui-monospace, Consolas, monospace", letterSpacing: 1 }}>{c.code}</Typography>
            </Box>
            <Box sx={{ textAlign: { sm: "right" } }}>
              <Typography color="text.secondary" sx={{ fontSize: 13 }}>ได้ {thaiDate(c.issuedOn)}</Typography>
              <Typography sx={{ fontSize: 13, fontWeight: 500, color: c.redeemedOn ? "text.secondary" : "#73560f" }}>
                {c.redeemedOn ? `รับของแล้ว ${thaiDate(c.redeemedOn)}` : "ยังไม่ได้รับของ"}
              </Typography>
            </Box>
          </Box>
        ))}
      </Paper>
    </Box>
  );
}
