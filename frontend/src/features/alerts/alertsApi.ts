"use client";
import { useQuery } from "@tanstack/react-query";
import { api } from "@/lib/api-client";
import type { components } from "@/lib/api-types";
import { useMe } from "@/lib/session";

/** HR ได้ช่อง helpTopicTitle กับ privateNote เพิ่ม หัวหน้าไม่มี 2 ช่องนี้ในคำตอบเลย */
export type AlertItem = components["schemas"]["HrAlertView"];
export type AlertType = AlertItem["type"];

export const typeLabel: Record<AlertType, string> = {
  feedback_overdue: "ฟีดแบ็กเกินกำหนด",
  no_buddy: "ยังไม่มี Buddy",
  no_one_to_ask: "ไม่มีคนให้ถาม",
};

/**
 * แจ้งเตือนของคนที่ล็อกอิน กระดิ่งกับการ์ดใช้ key เดียวกันเพราะเป็นข้อมูลชุดเดียวกัน
 * key มี id ผู้ใช้ สลับผู้ใช้แล้วไม่มีทางได้ของคนเก่า (session.ts ล้าง cache ด้วยอยู่แล้ว)
 */
export function useAlerts() {
  const me = useMe();
  const id = me.data?.id;
  const role = me.data?.role;
  return useQuery({
    queryKey: ["alerts", id],
    queryFn: () => api<AlertItem[]>("/alerts"),
    enabled: !!id && (role === "hr" || role === "manager"),
  });
}
