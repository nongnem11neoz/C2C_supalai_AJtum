"use client";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useRouter } from "next/navigation";
import { api, ApiError } from "@/lib/api-client";
import type { components } from "@/lib/api-types";

export type Me = components["schemas"]["MeResponse"];
export type Role = components["schemas"]["UserRole"];
export type MockUserGroup = components["schemas"]["MockUserGroup"];

/** หน้าแรกของแต่ละบทบาท */
export const homeOf = (role: Role) =>
  ({ hr: "/hr", manager: "/manager", department: "/department", new_hire: "/me", employee: "/login" })[role];

/** ผู้ใช้ที่ล็อกอินอยู่ ยังไม่ล็อกอินได้ data เป็น null (ไม่ถือว่าผิดพลาด) */
export function useMe() {
  return useQuery({
    queryKey: ["me"],
    queryFn: async () => {
      try {
        return await api<Me>("/me");
      } catch (e) {
        if (e instanceof ApiError && e.status === 401) return null;
        throw e;
      }
    },
  });
}

/** ล็อกอินจำลองแล้วไปหน้าแรกของบทบาทนั้น ใช้ทั้งหน้า login และปุ่มสลับผู้ใช้ในแถบเดโม */
export function useMockLogin() {
  const client = useQueryClient();
  const router = useRouter();
  return useMutation({
    mutationFn: async ({ userId }: { userId: string; role: Role }) => api("/auth/mock-login", "POST", { userId }),
    onSuccess: async (_, { role }) => {
      // ข้อมูลเรามีน้อย ล้างทั้งหมดง่ายกว่าไล่ทีละตัวและไม่พลาด
      client.clear();
      router.push(homeOf(role));
    },
  });
}

export function useLogout() {
  const client = useQueryClient();
  const router = useRouter();
  return useMutation({
    mutationFn: () => api("/auth/logout", "POST"),
    onSuccess: () => {
      client.clear();
      router.push("/login");
    },
  });
}
