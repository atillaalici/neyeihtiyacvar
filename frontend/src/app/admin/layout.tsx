import type { Metadata } from "next";

import AdminClientLayout from "./admin-client-layout";

export const metadata: Metadata = {
  title: "Yönetim Paneli",
  robots: {
    index: false,
    follow: false,
    nocache: true,
  },
};

export default function AdminLayout({
  children,
}: Readonly<{
  children: React.ReactNode;
}>) {
  return <AdminClientLayout>{children}</AdminClientLayout>;
}
