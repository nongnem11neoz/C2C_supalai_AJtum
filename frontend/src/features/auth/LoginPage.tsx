"use client";
import { useQuery } from "@tanstack/react-query";
import { Box, Button, Container, Paper, Typography } from "@mui/material";
import { EmptyState } from "@/components/EmptyState";
import { ErrorState } from "@/components/ErrorState";
import { LoadingState } from "@/components/LoadingState";
import { api } from "@/lib/api-client";
import { useMockLogin, type MockUserGroup } from "@/lib/session";
import { brand } from "@/theme/theme";

/** หน้าเลือกผู้ใช้ แทนการล็อกอินจริงด้วยบัญชีบริษัท */
export function LoginPage() {
  const { data: groups, isPending, error, refetch } = useQuery({
    queryKey: ["mock-users"],
    queryFn: () => api<MockUserGroup[]>("/auth/mock-users"),
  });
  const login = useMockLogin();

  return (
    <Container component="main" maxWidth="sm" sx={{ py: 5 }}>
      <Typography variant="h1" sx={{ color: brand.goldText }}>
        C2C Onboarding
      </Typography>
      <Typography sx={{ color: "text.secondary", mt: 0.5, mb: 3 }}>ล็อกอินจำลอง ระบบจริงจะใช้บัญชีพนักงานของบริษัท</Typography>

      {isPending && <LoadingState />}
      {error && <ErrorState error={error} onRetry={() => refetch()} />}
      {groups?.every((g) => g.users.length === 0) && <EmptyState message="ยังไม่มีผู้ใช้ให้เลือก" />}
      {login.error && <ErrorState error={login.error} onRetry={() => login.reset()} />}

      {groups
        ?.filter((g) => g.users.length > 0)
        .map((g) => (
          <Paper key={g.role} variant="outlined" sx={{ p: 2, mb: 2, borderColor: brand.gold }}>
            <Typography variant="h2" sx={{ mb: 1 }}>
              {g.label}
            </Typography>
            <Box sx={{ display: "flex", flexDirection: "column", gap: 1 }}>
              {g.users.map((u) => (
                <Button
                  key={u.id}
                  variant="outlined"
                  disabled={login.isPending}
                  onClick={() => login.mutate({ userId: u.id, role: g.role })}
                  sx={{ justifyContent: "space-between", color: "text.primary", borderColor: "divider" }}
                >
                  <span>{u.label}</span>
                  <Typography component="span" variant="body2" sx={{ color: "text.secondary" }}>
                    {u.position}
                  </Typography>
                </Button>
              ))}
            </Box>
          </Paper>
        ))}
    </Container>
  );
}
