"use client";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api } from "@/lib/api-client";
import type { components } from "@/lib/api-types";

export type Prize = components["schemas"]["PrizeView"];
export type HrCoupon = components["schemas"]["HrCouponView"];
export type PrizeInput = { name: string; unitCost: number | null; stock: number | null };

/** ของรางวัลทั้งหมด (HR) key แยกจากคูปอง เพราะเป็นข้อมูลคนละชุด */
export function useHrPrizes() {
  return useQuery({ queryKey: ["hr-prizes"], queryFn: () => api<Prize[]>("/hr/prizes") });
}

/** คูปองที่ออกไปแล้ว ยังไม่ให้ของอยู่บนสุด (API เรียงให้) */
export function useHrCoupons() {
  return useQuery({ queryKey: ["hr-coupons"], queryFn: () => api<HrCoupon[]>("/hr/coupons") });
}

export function useCreatePrize() {
  const client = useQueryClient();
  return useMutation({
    mutationFn: (body: PrizeInput) => api<Prize>("/hr/prizes", "POST", body),
    onSuccess: () => client.invalidateQueries({ queryKey: ["hr-prizes"] }),
  });
}

/** expectedStock คือจำนวนที่เห็นตอนโหลด ถ้ามีคนหมุนได้ไประหว่างนั้น API ตอบ 409 PRIZE_STOCK_CHANGED */
export function useUpdatePrize(id: string) {
  const client = useQueryClient();
  return useMutation({
    mutationFn: (body: PrizeInput & { isActive: boolean; expectedStock: number }) => api<Prize>(`/hr/prizes/${id}`, "PUT", body),
    onSettled: () => client.invalidateQueries({ queryKey: ["hr-prizes"] }),
  });
}

export function useRedeemCoupon() {
  const client = useQueryClient();
  return useMutation({
    mutationFn: (id: string) => api<HrCoupon>(`/hr/coupons/${id}/redeem`, "POST"),
    onSettled: () => client.invalidateQueries({ queryKey: ["hr-coupons"] }),
  });
}

/** แปลงช่องตัวเลขเป็นค่าที่ส่ง ว่างส่ง null ให้ API ตอบ "กรอก..." */
export function toNumber(value: string): number | null {
  const v = value.trim();
  return v === "" || Number.isNaN(Number(v)) ? null : Number(v);
}

export const baht = (n: number) => n.toLocaleString("th-TH");
