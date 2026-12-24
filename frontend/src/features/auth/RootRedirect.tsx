"use client";
import { useEffect } from "react";
import { useRouter } from "next/navigation";
import { Container } from "@mui/material";
import { ErrorState } from "@/components/ErrorState";
import { LoadingState } from "@/components/LoadingState";
import { homeOf, useMe } from "@/lib/session";

/** หน้า / พาไปหน้าแรกของบทบาท หรือหน้า login ถ้ายังไม่ได้ล็อกอิน */
export function RootRedirect() {
  const { data: me, error, refetch } = useMe();
  const router = useRouter();

  useEffect(() => {
    if (me === null) router.replace("/login");
    else if (me) router.replace(homeOf(me.role));
  }, [me, router]);

  return <Container sx={{ py: 3 }}>{error ? <ErrorState error={error} onRetry={() => refetch()} /> : <LoadingState />}</Container>;
}
