"use client";

import { useEffect, useState } from "react";
import { ShieldCheck, Menu, X, ExternalLink } from "lucide-react";
import Link from "next/link";
import { Navbar } from "@/components/site/Navbar";
import { AdminNav } from "@/components/admin/AdminNav";
import { usePathname, useRouter } from "next/navigation";

import { Button } from "@/components/ui/button";
import { apiBaseUrl } from "@/lib/api";
import {
  clearAuth,
  getAccessToken,
  getStoredUser,
} from "@/lib/auth";

const adminPageHeadings: Record<string, [string, string]> = {
  "/admin": [
    "Genel Bakış",
    "İhtiyaç taleplerini, işletme başvurularını, işletmeleri ve teklif hareketlerini tek ekrandan takip et."
  ],
  "/admin/talepler": [
    "İhtiyaç Talepleri",
    "Aktif ihtiyaç taleplerini, teklif durumlarını ve sonuçlanan işleri merkezi olarak takip et."
  ],
  "/admin/kategori-kutuphanesi": [
    "Kategori Kütüphanesi",
    "Ana Kategori → Alt Kategori → Hizmet · Türkçe alfabetik sıralama"
  ],
  "/admin/basvurular": [
    "İşletme Başvuruları",
    "Yeni işletme başvurularını dijital vitrin görünümünde inceleyin."
  ],
  "/admin/iletisim-talepleri": [
    "İletişim Talepleri",
    "İletişim formundan gönderilen kullanıcı mesajlarını görüntüleyin ve durumlarını yönetin."
  ],
  "/admin/isletmeler/yeni": [
    "Yeni İşletme Ekle",
    "İşletme hesabını oluştur, üyelik haklarını tanımla ve doğrudan yayınla."
  ],
  "/admin/isletmeler": [
    "İşletmeler",
    "Aktif işletme profillerini yönet. Pasife alınan işletmeler Pasifler bölümüne taşınır."
  ],
  "/admin/kullanicilar": [
    "Kullanıcılar",
    "Normal kullanıcı ve admin hesaplarını yönet. İşletme sahibi hesapları İşletmeler bölümünden yönetilir. Pasife alınan hesaplar Pasifler bölümüne taşınır."
  ],
  "/admin/pasifler": [
    "Pasifler",
    "Pasife alınmış kullanıcıları, işletmeleri ve ihtiyaç taleplerini ayrı sekmelerde yönet."
  ],
  "/admin/moderasyon": [
    "Moderasyon / İhlaller",
    "Moderasyona takılan işletmeleri inceleyin ve gerekli admin işlemini uygulayın."
  ],
  "/admin/promosyonlar": [
    "Promosyon Yönetimi",
    "Oda, kurum ve firmalara kampanya tanımla; toplu tek kullanımlık kod üret; kimlerin katıldığını ve sağlanan indirimi takip et."
  ],
  "/admin/muhasebe": [
    "Muhasebe Yönetimi",
    "Ödemeleri, faturaları, banka bilgilerini, paketleri ve kampanyaları yönetin."
  ],
  "/admin/islem-gecmisi": [
    "İşlem Geçmişi",
    "Admin kullanıcılarının kullanıcı ve işletmeler üzerinde yaptığı kritik işlemleri zaman sırasına göre takip et."
  ],
  "/admin/yetkiler": [
    "Admin Yetkileri",
    "Normal kullanıcılara ve işletme sahiplerine, ana hesap rollerini değiştirmeden yönetici yetkisi ver."
  ],
  "/admin/istatistik": [
    "Platform İstatistikleri",
    "Arama, işletme görüntülenme, telefon ve WhatsApp hareketlerini merkezi olarak takip et."
  ]
};

export default function AdminLayout({
  children,
}: Readonly<{
  children: React.ReactNode;
}>) {
  const [mobileMenuOpen, setMobileMenuOpen] = useState(false);
  const router = useRouter();
  const pathname = usePathname();
  const pageHeading = adminPageHeadings[pathname] ?? ["Yönetim Merkezi", ""];

  const [authorized, setAuthorized] = useState(false);
  const [checking, setChecking] = useState(true);
  const [developmentNonAdmin, setDevelopmentNonAdmin] =
    useState(false);
  const [promoting, setPromoting] = useState(false);
  const [error, setError] = useState("");

  useEffect(() => {
    const token = getAccessToken();
    const user = getStoredUser();

    if (!token || !user) {
      router.replace(
        `/giris?returnUrl=${encodeURIComponent(pathname)}`,
      );
      return;
    }

    if (user.role === "admin") {
      // eslint-disable-next-line react-hooks/set-state-in-effect
      setAuthorized(true);
      setChecking(false);
      return;
    }

    if (process.env.NODE_ENV === "development") {
      setDevelopmentNonAdmin(true);
      setChecking(false);
      return;
    }

    router.replace(
      user.role === "provider" ? "/panel" : "/hesabim",
    );
  }, [pathname, router]);

  async function promoteCurrentUser() {
    const token = getAccessToken();

    if (!token) {
      router.replace("/giris");
      return;
    }

    setPromoting(true);
    setError("");

    try {
      const response = await fetch(
        `${apiBaseUrl}/api/development/admin/promote-current`,
        {
          method: "POST",
          headers: {
            Authorization: `Bearer ${token}`,
          },
        },
      );

      const data = await response.json();

      if (!response.ok) {
        setError(
          data?.message ??
            "Admin yetkisi verilemedi.",
        );
        return;
      }

      clearAuth();
      router.replace(
        `/giris?returnUrl=${encodeURIComponent("/admin")}`,
      );
    } catch {
      setError("Sunucuya bağlanılamadı.");
    } finally {
      setPromoting(false);
    }
  }

  if (checking) {
    return (
      <div className="section-shell py-12">
        <div className="h-40 animate-pulse rounded-2xl border border-border bg-card" />
      </div>
    );
  }

  if (developmentNonAdmin) {
    return (
      <div className="section-shell py-12">
        <div className="mx-auto max-w-xl rounded-2xl border border-border bg-card p-8 text-center shadow-soft">
          <div className="mx-auto grid size-12 place-items-center rounded-full bg-primary/10">
            <ShieldCheck className="size-6 text-primary" />
          </div>

          <h1 className="mt-4 font-display text-2xl font-bold">
            Admin yetkisi gerekli
          </h1>

          <p className="mt-3 text-sm leading-6 text-muted-foreground">
            Bu hesap Admin rolünde değil. Development ortamında
            geliştirme hesabını bir kez Admin yapabilirsin.
            Production ortamında bu seçenek bulunmaz.
          </p>

          {error && (
            <div className="mt-4 rounded-xl border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">
              {error}
            </div>
          )}

          <Button
            type="button"
            className="mt-5"
            disabled={promoting}
            onClick={() => void promoteCurrentUser()}
          >
            {promoting
              ? "Admin yetkisi veriliyor..."
              : "Bu Geliştirme Hesabını Admin Yap"}
          </Button>

          <p className="mt-3 text-xs text-muted-foreground">
            İşlemden sonra yeni rolün JWT&apos;ye yansıması için
            tekrar giriş yapacaksın.
          </p>
        </div>
      </div>
    );
  }

  if (!authorized) {
    return null;
  }

  return (
    <div className="flex h-dvh flex-col bg-slate-50">
      <div className="relative z-[70] shrink-0">
        <Navbar />
      </div>
      <div className="relative flex min-h-0 flex-1 overflow-hidden">
      {mobileMenuOpen && (
        <button
          type="button"
          aria-label="Menüyü kapat"
          className="absolute inset-0 z-40 bg-black/50 lg:hidden"
          onClick={() => setMobileMenuOpen(false)}
        />
      )}

      <aside
        className={[
          "absolute inset-y-0 left-0 z-50 flex w-[307px] max-w-[90vw] shrink-0 flex-col bg-[#102c50] text-white transition-transform lg:static lg:translate-x-0",
          mobileMenuOpen ? "translate-x-0" : "-translate-x-full",
        ].join(" ")}
      >
        <div className="flex items-center justify-between border-b border-white/10 px-5 py-6">
          <div>
            <div className="text-xl font-bold">
              neye ihtiyaç <span className="text-orange-400">var</span>
            </div>
            <div className="mt-2 text-xs tracking-widest text-slate-300">
              YÖNETİM PANELİ
            </div>
          </div>
          <button
            type="button"
            aria-label="Menüyü kapat"
            className="lg:hidden"
            onClick={() => setMobileMenuOpen(false)}
          >
            <X className="size-5" />
          </button>
        </div>

        <div
          className="min-h-0 flex-1 overflow-y-auto"
          onClick={(event) => {
            if ((event.target as HTMLElement).closest("a")) {
              setMobileMenuOpen(false);
            }
          }}
        >
          <AdminNav />
        </div>

        <Link
          href="/"
          className="flex items-center gap-3 border-t border-white/10 px-5 py-5 text-sm text-slate-300 hover:text-white"
        >
          <ExternalLink className="size-4" />
          Ana Siteye Dön
        </Link>
      </aside>

      <div className="flex min-w-0 flex-1 flex-col">
        <header className="flex min-h-16 shrink-0 items-center gap-4 border-b border-slate-200 bg-white px-5 py-3">
          <button
            type="button"
            aria-label="Menüyü aç"
            aria-expanded={mobileMenuOpen}
            className="lg:hidden"
            onClick={() => setMobileMenuOpen(true)}
          >
            <Menu className="size-6" />
          </button>
          <ShieldCheck className="size-5 shrink-0 text-[#102c50]" />
          <div className="flex min-w-0 flex-wrap items-center gap-x-8 gap-y-1">
            <span className="text-[38px] leading-tight font-bold text-[#102c50]">
              {pageHeading[0]}
            </span>
            {pageHeading[1] && (
              <span className="text-sm text-muted-foreground">
                {pageHeading[1]}
              </span>
            )}
          </div>
        </header>

        <main className="min-h-0 min-w-0 flex-1 overflow-auto">
          {children}
        </main>
      </div>
      </div>
    </div>
  );
}
