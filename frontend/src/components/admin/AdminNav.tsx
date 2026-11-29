"use client";

import { AdminNotificationBadge } from "@/components/admin/AdminNotificationBadge";
import Link from "next/link";
import { usePathname } from "next/navigation";
import {
  Archive,
  Calculator,
  Building2,
  ClipboardList,
  History,
  LayoutDashboard,
  Mail,
  Store,
  ShieldAlert,
  TicketPercent,
  Users,
} from "lucide-react";

const items = [
  { href: "/admin", label: "Genel Bakış", icon: LayoutDashboard, exact: true },
  { href: "/admin/muhasebe", label: "Muhasebe", icon: Calculator },
  { href: "/admin/basvurular", label: "İşletme Başvuruları", icon: Building2 },
  { href: "/admin/isletmeler", label: "İşletmeler", icon: Store },
  { href: "/admin/kullanicilar", label: "Kullanıcılar", icon: Users },
  { href: "/admin/iletisim-talepleri", label: "İletişim Talepleri", icon: Mail },
  { href: "/admin/kategori-kutuphanesi", label: "Kategori Kütüphanesi", icon: ClipboardList },
  { href: "/admin/promosyonlar", label: "Promosyonlar", icon: TicketPercent },
  { href: "/admin/yetkiler", label: "Admin Yetkileri", icon: ShieldAlert },
  { href: "/admin/moderasyon", label: "Moderasyon", icon: ShieldAlert },
  { href: "/admin/talepler", label: "İhtiyaç Talepleri", icon: ClipboardList },
  { href: "/admin/istatistik", label: "İstatistikler", icon: LayoutDashboard },
  { href: "/admin/pasifler", label: "Pasifler", icon: Archive },
  { href: "/admin/islem-gecmisi", label: "İşlem Geçmişi", icon: History },
];

export function AdminNav() {
  const pathname = usePathname();

  const menuItems = items;

  return (
    <nav
      aria-label="Yönetim menüsü"
      className="flex flex-col gap-0.5 py-3"
    >
      {menuItems.map((item) => {
        const active = item.href === "/admin"
          ? pathname === item.href
          : pathname === item.href ||
            pathname.startsWith(`${item.href}/`);

        const Icon = item.icon;

        return (
          <Link
            key={item.href}
            href={item.href}
            aria-current={active ? "page" : undefined}
            className={[
              "flex min-h-11 items-center gap-3 border-l-[3px] px-5 py-2.5 text-xl font-medium transition-colors",
              active
                ? "border-orange-400 bg-white/10 text-orange-400"
                : "border-transparent text-slate-200 hover:bg-white/5 hover:text-white",
            ].join(" ")}
          >
            <Icon className="size-[18px] shrink-0" aria-hidden="true" />
            <span className="flex-1">{item.label}</span>
            {item.href === "/admin/iletisim-talepleri" && (
              <AdminNotificationBadge type="contactRequests" />
            )}
            {item.href === "/admin/basvurular" && (
              <AdminNotificationBadge type="providerApplications" />
            )}
          </Link>
        );
      })}
    </nav>
  );
}
