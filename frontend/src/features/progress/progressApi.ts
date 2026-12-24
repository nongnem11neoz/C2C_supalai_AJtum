"use client";
import { useEffect, useRef } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, ApiError } from "@/lib/api-client";
import type { components } from "@/lib/api-types";
import { thaiDate } from "@/lib/date";

export type Progress = components["schemas"]["ProgressResponse"];
export type Period = components["schemas"]["PeriodView"];
export type Goal = components["schemas"]["GoalView"];
export type Milestone = components["schemas"]["MilestoneView"];
export type Verdict = components["schemas"]["Verdict"];
export type NextTalk = components["schemas"]["NextTalk"];

/**
 * ความคืบหน้าของพนักงานใหม่ 1 คน key มี "progress" ต่อท้าย จะได้ไม่ชนกับข้อมูลพื้นฐาน ["new-hires", id]
 * หัวหน้า HR และพนักงานใหม่ใช้ key เดียวกันได้ เพราะเรียก endpoint เดียวกัน ได้ข้อมูลชุดเดียวกัน
 */
export function useProgress(newHireId: string | null | undefined) {
  return useQuery({
    queryKey: ["new-hires", newHireId, "progress"],
    queryFn: () => api<Progress>(`/new-hires/${newHireId}/progress`),
    enabled: !!newHireId,
  });
}

/** ส่งข้อมูลแล้วล้างข้อมูลทั้งหมด (SPEC ข้อ 5.1) ข้อมูลเรามีน้อย ง่ายกว่าไล่ทีละตัวและไม่พลาด */
export function useSave<T>(send: (input: T) => Promise<unknown>, onDone?: () => void) {
  const client = useQueryClient();
  return useMutation({
    mutationFn: send,
    onSuccess: async () => {
      await client.invalidateQueries();
      onDone?.();
    },
  });
}

/** ข้อความ error ของช่องนั้นจาก API (400 รายช่อง) */
export const fieldError = (error: unknown, field: string) =>
  error instanceof ApiError ? error.fields?.[field]?.[0] : undefined;

export const verdictText: Record<Verdict, string> = { on_track: "ไปได้ดี", adjust: "ควรปรับ" };

/** สีของป้ายฟีดแบ็ก ใช้สีของ StateLabel แต่ข้อความเป็นของฟีดแบ็กเสมอ */
export const verdictState = (v: Verdict) => (v === "on_track" ? "ready" : "at_risk");

export const milestoneText: Record<Milestone["kind"], string> = {
  day_60: "นัดคุยวันที่ 60",
  day_90: "นัดคุยวันที่ 90",
  final: "นัดคุยก่อนครบ 119 วัน",
};

/** "ครบกำหนดฟีดแบ็กรอบ 2 ศุกร์ 29 ม.ค. 2570" หรือ "นัดคุยวันที่ 90 พุธ 13 ม.ค. 2570" */
export function nextTalkText(t: NextTalk) {
  const what = t.kind === "period" ? `ฟีดแบ็กรอบ ${t.periodNo}` : milestoneText[t.kind as Milestone["kind"]] ?? t.kind;
  return `${thaiDate(t.on)} (${what})`;
}

export const periodRange = (p: Period) => `${thaiDate(p.startsOn)} – ${thaiDate(p.dueOn)}`;

/**
 * พนักงานใหม่เห็นฟีดแบ็กแล้ว ให้บันทึกว่าอ่านแล้ว (หัวหน้าแก้ไม่ได้อีก) ใช้ที่การ์ดหน้าแรกและ /me/goals
 * - เรียกเฉพาะเมื่อผู้ใช้เป็นพนักงานใหม่ คนอื่นเปิดดูไม่นับ (API ก็ตอบ 403 ให้คนอื่นอยู่แล้ว)
 * - ส่งแต่ละรอบครั้งเดียวต่อการเปิดหน้า และส่งเฉพาะรอบที่ readOn ยังว่าง หลังโหลดใหม่ readOn มีค่าแล้วจึงไม่ส่งซ้ำ ไม่วน
 */
export function useMarkFeedbackRead(periodIds: string[], isNewHire: boolean) {
  const client = useQueryClient();
  const sent = useRef(new Set<string>());
  const key = periodIds.join(",");
  useEffect(() => {
    if (!isNewHire) return;
    const unsent = key.split(",").filter((id) => id && !sent.current.has(id));
    if (unsent.length === 0) return;
    unsent.forEach((id) => sent.current.add(id));
    Promise.all(unsent.map((id) => api(`/periods/${id}/feedback/read`, "POST")))
      .then(() => client.invalidateQueries())
      .catch(() => unsent.forEach((id) => sent.current.delete(id)));
  }, [key, isNewHire, client]);
}
