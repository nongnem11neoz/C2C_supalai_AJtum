"use client";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api } from "@/lib/api-client";
import type { components } from "@/lib/api-types";
import { shortThaiDate } from "@/lib/date";

export type Schedule = components["schemas"]["ScheduleResponse"];
export type ScheduleGroup = components["schemas"]["ScheduleGroup"];
export type ScheduleItem = components["schemas"]["ScheduleItemView"];

/** ตารางเดือนแรกของพนักงานใหม่ที่ล็อกอินอยู่ หน้า /me/schedule และ TodayCard ใช้ข้อมูลชุดเดียวกัน */
export const SCHEDULE_KEY = ["me-schedule"] as const;

export function useSchedule() {
  return useQuery({ queryKey: SCHEDULE_KEY, queryFn: () => api<Schedule>("/me/schedule") });
}

/** "08:30:00" เป็น "08:30" */
export const hhmm = (time: string) => time.slice(0, 5);

/** "08:30–09:00" */
export const timeRange = (item: ScheduleItem) => `${hhmm(item.startTime)}–${hhmm(item.endTime)}`;

/** ช่วงวันของสัปดาห์ เดือนเดียวกัน "25–29 ม.ค." คนละเดือน "8 ก.พ.–12 ก.พ." (ตัดข้อความ ไม่คิดวันที่) */
export const weekRange = (from: string, to: string) =>
  from.slice(0, 7) === to.slice(0, 7) ? `${Number(from.slice(8, 10))}–${shortThaiDate(to)}` : `${shortThaiDate(from)}–${shortThaiDate(to)}`;

/** ใส่ค่า done ของรายการเดียวลงในข้อมูลที่จำไว้ ใช้ทั้งตอนเปลี่ยนทันทีและตอนกลับค่าเดิม */
function withDone(data: Schedule | undefined, id: string, done: boolean): Schedule | undefined {
  if (!data) return data;
  const set = (i: ScheduleItem) => (i.id === id ? { ...i, done } : i);
  return {
    ...data,
    groups: data.groups.map((g) => ({ ...g, items: g.items.map(set) })),
    todayItems: data.todayItems.map(set),
  };
}

/**
 * ติ๊กหรือเอาออก เปลี่ยนในหน้าทันทีก่อน API ตอบ ถ้าไม่ผ่านกลับค่าเดิมเฉพาะรายการนั้น แล้วส่งข้อความให้หน้าแสดงใต้รายการ
 * ไม่ทำให้ทั้งหน้าเป็น error (decisions Phase 7 ข้อ 13)
 */
export function useTick(onFailed: (id: string, message: string) => void) {
  const client = useQueryClient();
  return useMutation({
    mutationFn: ({ id, done }: { id: string; done: boolean }) => api<ScheduleItem>(`/me/schedule/${id}`, "PUT", { done }),
    onMutate: async ({ id, done }) => {
      await client.cancelQueries({ queryKey: SCHEDULE_KEY });
      client.setQueryData<Schedule>(SCHEDULE_KEY, (d) => withDone(d, id, done));
    },
    onError: (error, { id, done }) => {
      client.setQueryData<Schedule>(SCHEDULE_KEY, (d) => withDone(d, id, !done));
      onFailed(id, error instanceof Error ? error.message : "บันทึกไม่สำเร็จ ลองใหม่อีกครั้ง");
    },
    onSettled: () => client.invalidateQueries({ queryKey: SCHEDULE_KEY }),
  });
}
