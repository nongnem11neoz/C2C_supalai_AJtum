"use client";
import { useState } from "react";
import {
  Alert, Box, Button, Chip, Dialog, DialogActions, DialogContent, DialogContentText, DialogTitle, FormControlLabel,
  InputAdornment, Paper, Switch, TextField, Typography,
} from "@mui/material";
import { ApiError } from "@/lib/api-client";
import { thaiDate } from "@/lib/date";
import { ErrorState } from "@/components/ErrorState";
import { LoadingState } from "@/components/LoadingState";
import {
  baht, toNumber, useCreatePrize, useHrCoupons, useHrPrizes, useRedeemCoupon, useUpdatePrize, type HrCoupon, type Prize,
} from "./prizesApi";

/** ค่าที่กำลังแก้ในแถว เก็บเฉพาะช่องที่แก้ ช่องที่ไม่แก้ใช้ค่าจาก API */
type Draft = Partial<{ name: string; unitCost: string; stock: string; isActive: boolean }>;

const fieldOf = (p: Prize, d: Draft | undefined) => ({
  name: d?.name ?? p.name,
  unitCost: d?.unitCost ?? String(p.unitCost),
  stock: d?.stock ?? String(p.stock),
  isActive: d?.isActive ?? p.isActive,
});

const isDirty = (p: Prize, d: Draft | undefined) => {
  if (!d) return false;
  const f = fieldOf(p, d);
  return f.name !== p.name || f.unitCost !== String(p.unitCost) || f.stock !== String(p.stock) || f.isActive !== p.isActive;
};

/** จำนวนเต็มที่ไม่ติดลบเท่านั้นที่นับในงบ ช่องที่ยังกรอกไม่ถูกนับเป็น 0 */
const count = (v: string) => {
  const n = toNumber(v);
  return n !== null && n >= 0 && Number.isInteger(n) ? n : 0;
};

/**
 * หน้า /hr/prizes ของรางวัลและคูปองที่ออกไปแล้ว (decisions Phase 9 ข้อ 6, 9–11, 16)
 * งบสูงสุดที่เหลือคิดจากค่าที่กำลังแก้ทันที นับเฉพาะของที่เปิดใช้ ไม่มีปุ่มลบ ปิดใช้แทน
 */
export function PrizesPage() {
  const q = useHrPrizes();
  const [drafts, setDrafts] = useState<Record<string, Draft>>({});

  if (q.isPending) return <LoadingState />;
  if (q.isError) return <ErrorState error={q.error} onRetry={() => q.refetch()} />;
  const prizes = q.data;
  const rows = prizes.map((p) => ({ p, f: fieldOf(p, drafts[p.id]) }));
  const active = rows.filter((r) => r.f.isActive);
  const budget = active.reduce((sum, r) => sum + count(r.f.stock) * count(r.f.unitCost), 0);
  const left = active.reduce((sum, r) => sum + count(r.f.stock), 0);
  const given = prizes.reduce((sum, p) => sum + p.givenCount, 0);
  const editing = prizes.some((p) => isDirty(p, drafts[p.id]));

  const setDraft = (id: string, change: Draft | null) =>
    setDrafts((all) => {
      const next = { ...all };
      if (change === null) delete next[id];
      else next[id] = { ...next[id], ...change };
      return next;
    });

  return (
    <Box sx={{ maxWidth: 960 }}>
      <Typography component="h1" variant="h5" sx={{ fontWeight: 600, mb: 2 }}>ของรางวัล</Typography>

      <Paper variant="outlined" sx={{ p: 2, mb: 2, display: "flex", flexWrap: "wrap", gap: { xs: 1.5, sm: 4 } }} aria-live="polite">
        <Box>
          <Typography color="text.secondary" sx={{ fontSize: 13 }}>งบสูงสุดที่เหลือ</Typography>
          <Typography sx={{ fontSize: 22, fontWeight: 600 }}>{baht(budget)} บาท</Typography>
        </Box>
        <Box>
          <Typography color="text.secondary" sx={{ fontSize: 13 }}>ของที่เหลือในวงล้อ</Typography>
          <Typography sx={{ fontSize: 22, fontWeight: 600 }}>{baht(left)} ชิ้น</Typography>
        </Box>
        <Box>
          <Typography color="text.secondary" sx={{ fontSize: 13 }}>แจกไปแล้ว</Typography>
          <Typography sx={{ fontSize: 22, fontWeight: 600 }}>{baht(given)} ชิ้น</Typography>
        </Box>
        <Typography color="text.secondary" sx={{ fontSize: 13, flexBasis: "100%" }}>
          งบสูงสุดคือจำนวนที่เหลือคูณราคา นับเฉพาะของที่เปิดใช้{editing ? " รวมค่าที่กำลังแก้ซึ่งยังไม่บันทึก" : ""}
        </Typography>
      </Paper>

      <Paper variant="outlined" component="ul" sx={{ listStyle: "none", m: 0, p: 0, mb: 3 }}>
        {rows.map(({ p }) => (
          <PrizeRow key={p.id} prize={p} draft={drafts[p.id]} onChange={(c) => setDraft(p.id, c)} />
        ))}
      </Paper>

      <AddPrize />
      <CouponList />
    </Box>
  );
}

/** แถวของรางวัล แก้ได้เลย ปุ่มบันทึกขึ้นเฉพาะแถวที่แก้ จอแคบช่องเรียงลงเป็นการ์ด */
function PrizeRow({ prize: p, draft, onChange }: { prize: Prize; draft: Draft | undefined; onChange: (c: Draft | null) => void }) {
  const save = useUpdatePrize(p.id);
  const [stockChanged, setStockChanged] = useState(false);
  const f = fieldOf(p, draft);
  const dirty = isDirty(p, draft);
  const fields = save.error instanceof ApiError ? save.error.fields : undefined;
  const err = (k: string) => fields?.[k]?.[0];

  const onSave = () => {
    setStockChanged(false);
    save.mutate(
      { name: f.name, unitCost: toNumber(f.unitCost), stock: toNumber(f.stock), isActive: f.isActive, expectedStock: p.stock },
      {
        onSuccess: () => onChange(null),
        onError: (e) => {
          // มีคนหมุนได้ของนี้ไประหว่างแก้ ช่องจำนวนกลับเป็นจำนวนล่าสุด ช่องอื่นที่กำลังแก้ยังอยู่
          if (e instanceof ApiError && e.code === "PRIZE_STOCK_CHANGED") {
            setStockChanged(true);
            onChange({ stock: undefined });
          }
        },
      },
    );
  };

  return (
    <Box component="li" sx={{ p: 2, borderTop: 1, borderColor: "divider", "&:first-of-type": { borderTop: 0 }, bgcolor: f.isActive ? undefined : "#faf7f2" }}>
      <Box sx={{ display: "grid", gap: 1.5, gridTemplateColumns: { xs: "1fr 1fr", md: "minmax(0, 2.2fr) 1fr 1fr auto" }, alignItems: "start" }}>
        <TextField
          label="ชื่อของรางวัล" size="small" value={f.name} onChange={(e) => onChange({ name: e.target.value })}
          error={!!err("name")} helperText={err("name")} sx={{ gridColumn: { xs: "1 / -1", md: "auto" } }}
        />
        <TextField
          label="ราคา" size="small" type="number" value={f.unitCost} onChange={(e) => onChange({ unitCost: e.target.value })}
          error={!!err("unitCost")} helperText={err("unitCost")}
          slotProps={{ input: { endAdornment: <InputAdornment position="end">บาท</InputAdornment> }, htmlInput: { min: 0, step: 1 } }}
        />
        <TextField
          label="จำนวนที่เหลือ" size="small" type="number" value={f.stock} onChange={(e) => onChange({ stock: e.target.value })}
          error={!!err("stock")} helperText={err("stock")}
          slotProps={{ input: { endAdornment: <InputAdornment position="end">ชิ้น</InputAdornment> }, htmlInput: { min: 0, step: 1 } }}
        />
        <FormControlLabel
          sx={{ gridColumn: { xs: "1 / -1", md: "auto" }, m: 0, gap: 0.5 }}
          control={<Switch checked={f.isActive} onChange={(e) => onChange({ isActive: e.target.checked })} />}
          label={f.isActive ? "เปิดใช้" : "ปิดใช้"}
        />
      </Box>
      <Box sx={{ display: "flex", flexWrap: "wrap", alignItems: "center", gap: 1, mt: 1 }}>
        <Typography color="text.secondary" sx={{ fontSize: 13 }}>แจกไปแล้ว {p.givenCount} ชิ้น</Typography>
        {!p.isActive && <Chip size="small" label="ปิดใช้ ไม่อยู่ในวงล้อ" />}
        {dirty && (
          <Box sx={{ display: "flex", gap: 1, ml: "auto" }}>
            <Button size="small" onClick={() => { onChange(null); save.reset(); setStockChanged(false); }} disabled={save.isPending}>ยกเลิก</Button>
            <Button size="small" variant="contained" onClick={onSave} disabled={save.isPending}>{save.isPending ? "กำลังบันทึก…" : "บันทึก"}</Button>
          </Box>
        )}
      </Box>
      {save.isError && (
        <Alert severity="warning" sx={{ mt: 1 }}>
          {stockChanged ? `${save.error.message} ตอนนี้เหลือ ${p.stock} ชิ้น` : fields ? "ยังบันทึกไม่ได้ ดูช่องที่มีข้อความสีแดง" : save.error.message}
        </Alert>
      )}
    </Box>
  );
}

function AddPrize() {
  const add = useCreatePrize();
  const [form, setForm] = useState({ name: "", unitCost: "", stock: "" });
  const [added, setAdded] = useState<string | null>(null);
  const fields = add.error instanceof ApiError ? add.error.fields : undefined;
  const err = (k: string) => fields?.[k]?.[0];

  const onSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    setAdded(null);
    add.mutate(
      { name: form.name, unitCost: toNumber(form.unitCost), stock: toNumber(form.stock) },
      { onSuccess: (p) => { setAdded(p.name); setForm({ name: "", unitCost: "", stock: "" }); } },
    );
  };

  return (
    <Box component="section" sx={{ mb: 4 }}>
      <Typography component="h2" variant="h6" sx={{ fontWeight: 600, mb: 1 }}>เพิ่มของรางวัล</Typography>
      <Paper variant="outlined" component="form" onSubmit={onSubmit} noValidate sx={{ p: 2 }}>
        <Box sx={{ display: "grid", gap: 1.5, gridTemplateColumns: { xs: "1fr 1fr", md: "minmax(0, 2.2fr) 1fr 1fr auto" }, alignItems: "start" }}>
          <TextField
            label="ชื่อของรางวัล" size="small" value={form.name} onChange={(e) => setForm({ ...form, name: e.target.value })}
            error={!!err("name")} helperText={err("name") ?? "2–50 ตัวอักษร"} sx={{ gridColumn: { xs: "1 / -1", md: "auto" } }}
          />
          <TextField
            label="ราคา" size="small" type="number" value={form.unitCost} onChange={(e) => setForm({ ...form, unitCost: e.target.value })}
            error={!!err("unitCost")} helperText={err("unitCost")}
            slotProps={{ input: { endAdornment: <InputAdornment position="end">บาท</InputAdornment> }, htmlInput: { min: 0, step: 1 } }}
          />
          <TextField
            label="จำนวน" size="small" type="number" value={form.stock} onChange={(e) => setForm({ ...form, stock: e.target.value })}
            error={!!err("stock")} helperText={err("stock")}
            slotProps={{ input: { endAdornment: <InputAdornment position="end">ชิ้น</InputAdornment> }, htmlInput: { min: 0, step: 1 } }}
          />
          <Button type="submit" variant="contained" disabled={add.isPending} sx={{ gridColumn: { xs: "1 / -1", md: "auto" }, justifySelf: "start" }}>
            เพิ่ม
          </Button>
        </Box>
        <Box aria-live="polite">
          {add.isError && <Alert severity="warning" sx={{ mt: 1.5 }}>{fields ? "ยังเพิ่มไม่ได้ ดูช่องที่มีข้อความสีแดง" : add.error.message}</Alert>}
          {added && <Alert severity="success" sx={{ mt: 1.5 }} onClose={() => setAdded(null)}>เพิ่ม &quot;{added}&quot; แล้ว อยู่ท้ายวงล้อ</Alert>}
        </Box>
      </Paper>
    </Box>
  );
}

/** รหัสที่ค้น ตัดช่องว่าง ไม่สนตัวพิมพ์เล็กใหญ่ */
const normalize = (s: string) => s.trim().toUpperCase();

/** คูปองที่ออกไปแล้ว ยังไม่ให้ของอยู่บนสุด ปุ่ม "ให้ของแล้ว" ต้องยืนยันก่อนเพราะย้อนไม่ได้ */
function CouponList() {
  const q = useHrCoupons();
  const [search, setSearch] = useState("");
  const [confirm, setConfirm] = useState<HrCoupon | null>(null);
  const [done, setDone] = useState<string | null>(null);

  const list = (q.data ?? []).filter((c) => c.code.toUpperCase().includes(normalize(search)));

  return (
    <Box component="section">
      <Typography component="h2" variant="h6" sx={{ fontWeight: 600, mb: 1 }}>คูปองที่ออกไปแล้ว</Typography>
      <TextField
        label="ค้นด้วยรหัสรับของ" size="small" value={search} onChange={(e) => setSearch(e.target.value)}
        placeholder="เช่น C2C-7KQ2MX" sx={{ mb: 1.5, width: "100%", maxWidth: 320 }}
      />
      <Box aria-live="polite">
        {done && <Alert severity="success" sx={{ mb: 1.5 }} onClose={() => setDone(null)}>{done}</Alert>}
      </Box>
      {q.isPending ? <LoadingState /> : q.isError ? <ErrorState error={q.error} onRetry={() => q.refetch()} /> : (
        <Paper variant="outlined" component="ul" sx={{ listStyle: "none", m: 0, px: 2, py: 0.5 }}>
          {list.length === 0 && (
            <Typography component="li" color="text.secondary" sx={{ py: 1.25 }}>
              {q.data.length === 0 ? "ยังไม่มีคูปอง" : "ไม่พบรหัสนี้"}
            </Typography>
          )}
          {list.map((c) => (
            <Box
              component="li" key={c.id}
              sx={{ py: 1.25, borderTop: 1, borderColor: "divider", "&:first-of-type": { borderTop: 0 }, display: "flex", flexWrap: "wrap", justifyContent: "space-between", alignItems: "center", gap: 1 }}
            >
              <Box sx={{ minWidth: 0 }}>
                <Typography sx={{ fontWeight: 500 }}>{c.newHireName} · {c.prizeName}</Typography>
                <Typography sx={{ fontFamily: "ui-monospace, Consolas, monospace", letterSpacing: 1 }}>{c.code}</Typography>
                <Typography color="text.secondary" sx={{ fontSize: 13 }}>ได้ {thaiDate(c.issuedOn)}</Typography>
              </Box>
              {c.redeemedOn ? (
                <Typography color="text.secondary" sx={{ fontSize: 13 }}>ให้ของแล้ว {thaiDate(c.redeemedOn)}</Typography>
              ) : (
                <Box sx={{ display: "flex", alignItems: "center", gap: 1 }}>
                  <Typography sx={{ fontSize: 13, color: "#73560f", fontWeight: 500 }}>ยังไม่ให้ของ</Typography>
                  <Button size="small" variant="outlined" onClick={() => setConfirm(c)}>ให้ของแล้ว</Button>
                </Box>
              )}
            </Box>
          ))}
        </Paper>
      )}
      <RedeemDialog coupon={confirm} onClose={() => setConfirm(null)} onDone={(c) => { setConfirm(null); setDone(`บันทึกแล้วว่าให้ ${c.prizeName} กับ ${c.newHireName} (${c.code})`); }} />
    </Box>
  );
}

function RedeemDialog({ coupon, onClose, onDone }: { coupon: HrCoupon | null; onClose: () => void; onDone: (c: HrCoupon) => void }) {
  const redeem = useRedeemCoupon();
  const close = () => { redeem.reset(); onClose(); };
  return (
    <Dialog open={coupon !== null} onClose={close} aria-labelledby="redeem-title" fullWidth maxWidth="xs">
      {coupon && (
        <>
          <DialogTitle id="redeem-title">ให้ของกับ {coupon.newHireName} แล้วใช่ไหม</DialogTitle>
          <DialogContent>
            <DialogContentText>
              {coupon.prizeName} รหัส {coupon.code} บันทึกแล้วย้อนไม่ได้ ใช้รหัสนี้รับของอีกไม่ได้
            </DialogContentText>
            {redeem.isError && <Alert severity="warning" sx={{ mt: 1.5 }}>{redeem.error.message}</Alert>}
          </DialogContent>
          <DialogActions>
            <Button onClick={close} disabled={redeem.isPending}>ยกเลิก</Button>
            {!(redeem.error instanceof ApiError && redeem.error.code === "COUPON_REDEEMED") && (
              <Button
                variant="contained" disabled={redeem.isPending}
                onClick={() => redeem.mutate(coupon.id, { onSuccess: (c) => { redeem.reset(); onDone(c); } })}
              >
                ยืนยันว่าให้ของแล้ว
              </Button>
            )}
          </DialogActions>
        </>
      )}
    </Dialog>
  );
}
