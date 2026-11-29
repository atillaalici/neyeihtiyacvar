import type { Metadata } from "next";
import type { ReactNode } from "react";

export const metadata: Metadata = {
  title: "Güvenli Giriş",
  description: "Güvenli hesap doğrulama ekranı.",
  robots: {
    index: false,
    follow: false,
    nocache: true,
    googleBot: {
      index: false,
      follow: false,
      noarchive: true,
      nosnippet: true,
    },
  },
  referrer: "no-referrer",
};

export default function MagicLoginLayout({
  children,
}: {
  children: ReactNode;
}) {
  return children;
}
