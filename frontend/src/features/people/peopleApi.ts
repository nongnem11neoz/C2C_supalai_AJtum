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

/** คำตอบของ HR ที่พนักงานใหม่ยังไม่ได้อ่าน (นับเฉพาะคำตอบล่าสุดของแต่ละหัวข้อ เพราะหน้าแสดงอันนั้น) */
export function unreadAnswers(people: People | undefined) {
  return (people?.topics ?? [])
    .filter((t) => t.lastAnswered && !t.lastAnswered.answerReadOn)
    .map((t) => ({ topicId: t.id, title: t.title, askId: t.lastAnswered!.id }));
}

export const topicAnchor = (topicId: string) => `topic-${topicId}`;
export const PEOPLE_PATH = "/me/people";

/** ไปที่การ์ดหัวข้อใน /me/people ถ้าอยู่หน้านั้นอยู่แล้ว เปลี่ยน URL อย่างเดียวหน้าไม่เลื่อน จึงเลื่อนเอง */
export function goToTopic(topicId: string, pathname: string, push: (href: string) => void) {
  const hash = `#${topicAnchor(topicId)}`;
  if (pathname === PEOPLE_PATH) {
    window.history.replaceState(null, "", `${PEOPLE_PATH}${hash}`);
    document.getElementById(topicAnchor(topicId))?.scrollIntoView({ behavior: "smooth", block: "start" });
  } else push(`${PEOPLE_PATH}${hash}`);
}
