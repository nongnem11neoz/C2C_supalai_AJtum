import type { Metadata } from "next";
import type { ReactNode } from "react";
import "@fontsource/prompt/400.css";
import "@fontsource/prompt/500.css";
import "@fontsource/prompt/600.css";
import { Providers } from "@/components/providers";

export const metadata: Metadata = { title: "C2C Onboarding", icons: { icon: "data:," } };

export default function RootLayout({ children }: { children: ReactNode }) {
  return (
    <html lang="th">
      <body>
        <Providers>{children}</Providers>
      </body>
    </html>
  );
}
