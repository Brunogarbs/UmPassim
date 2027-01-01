import type { Metadata, Viewport } from "next";
import { Gabarito } from "next/font/google";
import { AvisoDeEspera } from "@/components/AvisoDeEspera";
import "./globals.css";

const gabarito = Gabarito({ variable: "--font-gabarito", subsets: ["latin"] });

export const metadata: Metadata = {
  title: { default: "UmPassim", template: "%s · UmPassim" },
  description: "Suas metas do ano em ações da semana. Um passim por semana.",
  applicationName: "UmPassim",
  appleWebApp: { capable: true, title: "UmPassim", statusBarStyle: "default" },
  formatDetection: { telephone: false },
};

export const viewport: Viewport = {
  themeColor: "#2F6354",
  width: "device-width",
  initialScale: 1,
  viewportFit: "cover",
};

export default function RootLayout({ children }: LayoutProps<"/">) {
  return (
    <html lang="pt-BR" className={`${gabarito.variable} h-full antialiased`}>
      <body className="flex min-h-full flex-col font-sans">
        {children}
        <AvisoDeEspera />
      </body>
    </html>
  );
}
