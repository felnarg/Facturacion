import type { Metadata } from "next";
import { Geist, Geist_Mono } from "next/font/google";
import "./globals.css";
import { AuthProvider } from "@/components/AuthProvider";
import { AppShell } from "@/components/AppShell";
import { DevModeProvider } from "@/context/DevModeContext";
import { DevModeToggle } from "@/components/DevModeToggle";
import { SupportTicketBubble } from "@/components/SupportTicketBubble";

const geistSans = Geist({
  variable: "--font-geist-sans",
  subsets: ["latin"],
});

const geistMono = Geist_Mono({
  variable: "--font-geist-mono",
  subsets: ["latin"],
});

export const metadata: Metadata = {
  title: "Zupply — Operación y facturación",
  description: "Aplicación web de Zupply para catálogo, inventario, ventas y facturación electrónica",
};

export default function RootLayout({
  children,
}: Readonly<{
  children: React.ReactNode;
}>) {
  return (
    <html lang="es">
      <body
        className={`${geistSans.variable} ${geistMono.variable} antialiased`}
      >
        <DevModeProvider>
          <DevModeToggle />
          <AuthProvider>
            <AppShell>{children}</AppShell>
            <SupportTicketBubble />
          </AuthProvider>
        </DevModeProvider>
      </body>
    </html>
  );
}
