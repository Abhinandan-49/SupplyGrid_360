import type { Metadata } from "next";
import "./globals.css";

export const metadata: Metadata = {
  title: "SupplyGrid 360 — Warehouse Stock & Supply Chain Control Tower",
  description:
    "Real-time warehouse inventory tracking, stock movements, and low-stock alert monitoring built with Next.js, .NET 8 Minimal APIs, and Redis.",
};

export default function RootLayout({
  children,
}: Readonly<{
  children: React.ReactNode;
}>) {
  return (
    <html lang="en">
      <body className="min-h-screen font-sans">{children}</body>
    </html>
  );
}
