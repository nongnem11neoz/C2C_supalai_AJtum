"use client";
import { useQuery } from "@tanstack/react-query";
import { api } from "@/lib/api-client";
import type { components } from "@/lib/api-types";

export type People = components["schemas"]["PeopleResponse"];
export type HelpTopic = components["schemas"]["HelpTopicView"];
export type Ask = components["schemas"]["AskView"];
export type Contact = components["schemas"]["PersonContact"];

/** คนของพนักงานใหม่ที่ล็อกอินอยู่ key ขึ้นต้นด้วย "me-" เหมือนข้อมูลอื่นของ /me และไม่ชนกับ ["me"] ของผู้ใช้ */
export function usePeople() {
  return useQuery({ queryKey: ["me-people"], queryFn: () => api<People>("/me/people") });
}
