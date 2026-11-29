"use client";

import {
  BadgeCheck,
  ShieldCheck,
  Sparkles,
  Zap,
} from "lucide-react";

import { SiteLayout } from "@/components/site/SiteLayout";
import { MembershipPlanCards } from "@/components/membership/MembershipPlanCards";

export default function MembershipPage() {
  return (
    <SiteLayout>
      <main className="relative overflow-hidden bg-background">
        <div className="pointer-events-none absolute -left-24 top-16 size-80 rounded-full bg-orange-500/8 blur-3xl" />
        <div className="pointer-events-none absolute -right-20 top-80 size-96 rounded-full bg-sky-500/8 blur-3xl" />

        <section className="section-shell relative py-10 sm:py-12 lg:py-16">
          <div className="mx-auto max-w-3xl text-center px-1">
            <div className="mx-auto inline-flex items-center gap-2 rounded-full border border-orange-200 bg-orange-50 px-4 py-2 text-sm font-semibold text-orange-700">
              <Sparkles className="size-4" />
              İşletmenize uygun üyelik
            </div>

            <h1 className="mt-4 font-display text-3xl font-bold tracking-tight text-foreground sm:text-4xl xl:text-5xl">
              Yıllık üyeliğini seç.
              <span className="block text-orange-500">İşine odaklan.</span>
            </h1>

            <p className="mx-auto mt-4 max-w-2xl text-sm leading-6 text-muted-foreground sm:text-base sm:leading-7 xl:text-lg">
              Teklif başına ücret yok. Komisyon yok. Sürpriz maliyet yok.
              Ödediğiniz tutar yıllık dijital üyelik ve dijital vitrin hizmetiniz içindir.
              İhtiyacınıza uygun paketi seçin, hizmet haklarınızı üyelik süreniz
              boyunca istediğiniz zaman kullanın.
            </p>
          </div>

          <MembershipPlanCards />

          <div className="mx-auto mt-8 grid max-w-5xl gap-3 rounded-3xl border border-border bg-card/80 p-4 shadow-sm sm:grid-cols-3 xl:mt-10 xl:p-6">
            <div className="flex items-center gap-3">
              <ShieldCheck className="size-5 text-emerald-600" />
              <span className="text-sm font-semibold">Komisyon %0</span>
            </div>
            <div className="flex items-center gap-3">
              <Zap className="size-5 text-orange-500" />
              <span className="text-sm font-semibold">Teklif başına ücret yok</span>
            </div>
            <div className="flex items-center gap-3">
              <BadgeCheck className="size-5 text-sky-600" />
              <span className="text-sm font-semibold">12 ay üyelik · Otomatik yenileme yok</span>
            </div>
          </div>


        </section>
      </main>
    </SiteLayout>
  );
}