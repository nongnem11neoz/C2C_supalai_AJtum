"use client";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api } from "@/lib/api-client";
import type { components } from "@/lib/api-types";

export type Missions = components["schemas"]["MissionsResponse"];
export type Mission = components["schemas"]["MissionView"];
export type HrNotes = components["schemas"]["HrMissionNotes"];
/** หัวหน้าได้แค่ 3 ช่องนี้ API ไม่ส่งรายงานวันแรกและตั๋วมาเลย */
export type ManagerNotes = Pick<HrNotes, "name" | "hello" | "askManager">;
export type HelloNote = components["schemas"]["HelloNote"];
export type Day1Note = components["schemas"]["Day1Note"];
export type AskNote = components["schemas"]["AskNote"];
export type MeetNote = components["schemas"]["MeetNote"];

/** ภารกิจของพนักงานใหม่ที่ล็อกอินอยู่ */
export function useMissions() {
  return useQuery({ queryKey: ["me-missions"], queryFn: () => api<Missions>("/me/missions") });
}

/** สิ่งที่พนักงานใหม่คนนั้นส่งมา เท่าที่บทบาทของคนเปิดเห็นได้ key แยกตามคน */
export function useMissionNotes(newHireId: string) {
  return useQuery({
    queryKey: ["mission-notes", newHireId],
    queryFn: () => api<HrNotes | ManagerNotes>(`/new-hires/${newHireId}/mission-notes`),
  });
}

/**
 * ส่งภารกิจ ส่งแล้วโหลดทุกอย่างใหม่ เพราะชื่อเล่นเปลี่ยนชื่อทุกหน้า และคนที่รู้จักขึ้นในหน้า "เรื่องนี้ถามใคร"
 * ส่งไม่ผ่าน error อยู่ใน mutation ของฟอร์มนั้น หน้าอื่นไม่เป็น error
 */
export function useSubmitMission(code: string, onDone: (title: string) => void) {
  const client = useQueryClient();
  return useMutation({
    mutationFn: (body: unknown) => api<components["schemas"]["MissionSubmitResponse"]>(`/me/missions/${code}`, "POST", body),
    onSuccess: async (r) => {
      onDone(r.mission.title);
      await client.invalidateQueries();
    },
  });
}

export const itemNames = { notebook: "โน้ตบุ๊ก", email: "อีเมลและระบบ", card: "บัตรพนักงาน", desk: "โต๊ะทำงาน" } as const;
export type ItemCode = keyof typeof itemNames;
export const itemStates = { ready: "ได้แล้ว", late: "ได้แต่ช้า", missing: "ยังไม่ได้" } as const;
export type ItemState = keyof typeof itemStates;
export const feelings = ["แย่", "กังวล", "โอเค", "ตื่นเต้น"] as const;

/** บรรทัดบอกว่าใครเห็นคำตอบ (decisions Phase 8 ข้อ 2) */
export const whoSees: Record<string, string> = {
  hello: "หัวหน้าและ HR เห็นคำตอบนี้",
  day1_report: "HR เห็นคนเดียว หัวหน้าไม่เห็น",
  ask_manager: "หัวหน้าและ HR เห็นคำตอบนี้",
  meet_three: "เห็นแค่คุณ",
};

export const ASK_NOTE = "หัวหน้าจะเห็นคำถามนี้ก่อนคุยกัน และตอบตอนคุย";

export type Segment = components["schemas"]["WheelSegmentView"];
export type Coupon = components["schemas"]["CouponView"];
export type SpinResult = components["schemas"]["SpinResponse"];

/**
 * หมุนวงล้อ ไม่โหลดข้อมูลใหม่ตอนได้ผล ต้องรอวงล้อหยุดก่อน (หน้าเรียก invalidate เอง)
 * ไม่งั้นช่องจะเปลี่ยนกลางทางแล้วหยุดไม่ตรงของที่ได้ (SPEC ข้อ 8.8)
 */
export function useSpin() {
  return useMutation({ mutationFn: () => api<SpinResult>("/me/spin", "POST") });
}
