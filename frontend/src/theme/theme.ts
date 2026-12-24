"use client";
import { createTheme } from "@mui/material/styles";

/** สีของสถานะ ใช้คู่กับข้อความเสมอ ห้ามใช้สีอย่างเดียว */
export const stateColors = {
  ready: { text: "#1c7a2b", tint: "#e6f4e8" },
  at_risk: { text: "#865300", tint: "#fff3dc" },
  blocked: { text: "#b3241c", tint: "#fdeae8" },
} as const;

export const brand = { gold: "#c4a052", goldText: "#73560f", header: "#f5ede4", demoBar: "#2f2a20", demoText: "#efe6d6" } as const;

export const theme = createTheme({
  palette: {
    primary: { main: "#8c6b20", contrastText: "#ffffff" },
    background: { default: "#ffffff", paper: "#ffffff" },
    text: { primary: "#1d1a15", secondary: "#665e51" },
    divider: "#dccda9",
  },
  typography: {
    fontFamily: "Prompt, 'Noto Sans Thai', sans-serif",
    h1: { fontSize: 23, fontWeight: 600, lineHeight: 1.45 },
    h2: { fontSize: 17, fontWeight: 600, lineHeight: 1.5 },
    body1: { fontSize: 15, lineHeight: 1.65 },
    body2: { fontSize: 13, lineHeight: 1.6 },
  },
  shape: { borderRadius: 8 },
  components: {
    MuiButton: {
      defaultProps: { disableElevation: true },
      styleOverrides: { root: { textTransform: "none", borderRadius: 6 } },
    },
    // ปุ่มปิดของ Alert ค่าเดิมของ MUI เป็นภาษาอังกฤษ "Close" โปรแกรมอ่านจอจะอ่านคำนี้
    MuiAlert: { defaultProps: { closeText: "ปิด" } },
  },
});
