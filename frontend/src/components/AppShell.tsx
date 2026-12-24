"use client";
import { useEffect, type ReactNode } from "react";
import Link from "next/link";
import { usePathname, useRouter } from "next/navigation";
import { Box, Button, Container, Typography } from "@mui/material";
import { AlertBell } from "@/features/alerts/AlertBell";
import { AnswerBell } from "@/features/people/NewAnswers";
import { DemoBar } from "@/components/DemoBar";
import { ErrorState } from "@/components/ErrorState";
import { LoadingState } from "@/components/LoadingState";
import { homeOf, useLogout, useMe, type Role } from "@/lib/session";
import { brand } from "@/theme/theme";

type MenuItem = { href: string; label: string };

// เมนูตามบทบาท ซ่อนเมนูเป็นแค่ความสะดวก การป้องกันจริงอยู่ที่ API
const menus: Record<Role, MenuItem[]> = {
  hr: [
    { href: "/hr", label: "ภาพรวม" },
    { href: "/hr/prizes", label: "ของรางวัล" },
  ],
  manager: [{ href: "/manager", label: "ภาพรวม" }],
  department: [{ href: "/department", label: "งานของฝ่าย" }],
  new_hire: [
    { href: "/me", label: "หน้าแรก" },
    { href: "/me/schedule", label: "ตารางเดือนแรก" },
    { href: "/me/goals", label: "เป้าหมาย" },
    { href: "/me/people", label: "เรื่องนี้ถามใคร" },
    { href: "/me/documents", label: "เอกสาร" },
    { href: "/me/missions", label: "ภารกิจ" },
  ],
  employee: [],
};

/** โครงของทุกหน้าหลังล็อกอิน: แถบเดโม หัวเว็บ และเมนู ถ้ายังไม่ล็อกอินหรือบทบาทไม่ตรง จะพาไปหน้าที่ถูก */
export function AppShell({ role, children }: { role: Role; children: ReactNode }) {
  const { data: me, isPending, error, refetch } = useMe();
  const router = useRouter();

  useEffect(() => {
    if (me === null) router.replace("/login");
    else if (me && me.role !== role) router.replace(homeOf(me.role));
  }, [me, role, router]);

  if (error) return <ErrorState error={error} onRetry={() => refetch()} />;
  // ระหว่างโหลด หรือกำลังพาไปหน้าอื่น
  if (isPending || !me || me.role !== role) return <LoadingState />;

  return (
    <>
      <DemoBar />
      {/* ฝ่ายแสดงชื่อฝ่ายต่อท้ายชื่อ เช่น "ก้อง (ฝ่าย IT)" */}
      <Header role={me.role} name={me.role === "department" ? me.label : me.name} />
      <Container component="main" maxWidth="lg" sx={{ py: 3, px: { xs: 2, sm: 3 } }}>
        {children}
      </Container>
    </>
  );
}

function Header({ role, name }: { role: Role; name: string }) {
  const pathname = usePathname();
  const logout = useLogout();
  // หน้าแรกของบทบาท (เช่น /me) ต้องตรงทั้งคำ ไม่งั้นทุกหน้าย่อยจะขึ้นว่าอยู่หน้าแรกด้วย
  const isActive = (href: string) => (href === homeOf(role) ? pathname === href : pathname.startsWith(href));

  return (
    <Box component="header" sx={{ bgcolor: brand.header, borderBottom: 1, borderColor: brand.gold }}>
      <Container maxWidth="lg" sx={{ px: { xs: 2, sm: 3 } }}>
        <Box sx={{ display: "flex", alignItems: "center", gap: 1, py: 1 }}>
          <Typography component={Link} href={homeOf(role)} sx={{ fontWeight: 600, fontSize: 17, color: brand.goldText, textDecoration: "none", mr: "auto" }}>
            C2C Onboarding
          </Typography>
          {(role === "hr" || role === "manager") && <AlertBell />}
          {role === "new_hire" && <AnswerBell />}
          <Typography sx={{ fontSize: 13, color: "text.secondary" }}>{name}</Typography>
          <Button size="small" disabled={logout.isPending} onClick={() => logout.mutate()}>
            ออกจากระบบ
          </Button>
        </Box>
        <Box component="nav" aria-label="เมนูหลัก" sx={{ display: "flex", gap: 0.5, overflowX: "auto", pb: 0.5 }}>
          {menus[role].map((m) => (
            <Button
              key={m.href}
              component={Link}
              href={m.href}
              size="small"
              aria-current={isActive(m.href) ? "page" : undefined}
              sx={{
                flexShrink: 0,
                color: isActive(m.href) ? brand.goldText : "text.secondary",
                fontWeight: isActive(m.href) ? 600 : 400,
                borderBottom: 2,
                borderColor: isActive(m.href) ? brand.gold : "transparent",
                borderRadius: 0,
              }}
            >
              {m.label}
            </Button>
          ))}
        </Box>
      </Container>
    </Box>
  );
}
