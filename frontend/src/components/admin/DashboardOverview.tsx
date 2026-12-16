"use client";

import { useEffect, useState } from "react";
import Link from "next/link";
import {
  PieChart,
  Pie,
  Cell,
  Tooltip,
  ResponsiveContainer,
} from "recharts";
import { ArrowUpRight } from "lucide-react";
import { adminFetch } from "@/lib/admin-api";
import { apiBaseUrl } from "@/lib/api";

type OverviewData = {
  membershipDistribution: {
    name: string;
    count: number;
  }[];
  finance: {
    pendingPaymentCount: number;
    pendingPaymentAmount: number;
    pendingInvoiceCount: number;
    pendingInvoiceAmount: number;
  };
  platform: {
    activeUsers: number;
    activeProviders: number;
    expiringMemberships: number;
  };
  regions: {
    city: string;
    district: string;
    count: number;
  }[];
  engagement: {
    searches: number;
    profileViews: number;
    phoneClicks: number;
    whatsappClicks: number;
  };
  operations: {
    newContactRequests: number;
    unmatchedSearches: number;
  };
};

const colors = [
  "#2563eb",
  "#f97316",
  "#059669",
  "#8b5cf6",
  "#64748b",
];

const number = (value: number) =>
  value.toLocaleString("tr-TR");

const money = (value: number) =>
  value.toLocaleString("tr-TR", {
    style: "currency",
    currency: "TRY",
  });

function SectionHeading({
  title,
  description,
  href,
}: {
  title: string;
  description: string;
  href?: string;
}) {
  return (
    <div className="mb-6 flex items-start justify-between gap-3">
      <div>
        <h2 className="text-lg font-bold text-slate-900">
          {title}
        </h2>
        <p className="mt-1 text-sm text-slate-500">
          {description}
        </p>
      </div>
      {href && (
        <Link
          href={href}
          className="shrink-0 text-slate-500 hover:text-blue-600"
          aria-label={`${title} detayları`}
        >
          <ArrowUpRight className="size-5" />
        </Link>
      )}
    </div>
  );
}

export default function DashboardOverview({
  pendingApplications,
}: {
  pendingApplications: number;
}) {
  const [data, setData] = useState<OverviewData | null>(null);
  const [error, setError] = useState("");
  const [retry, setRetry] = useState(0);

  useEffect(() => {
    let active = true;
    const controller = new AbortController();

    async function load() {
      try {
        const response = await adminFetch(
          `${apiBaseUrl}/api/admin/dashboard/overview`,
          {
            cache: "no-store",
            signal: controller.signal,
          },
        );

        if (!response.ok) {
          throw new Error(`HTTP ${response.status}`);
        }

        const result = (await response.json()) as OverviewData;

        if (active) setData(result);
      } catch (err) {
        if (active) {
          setError(
            err instanceof Error ? err.message : "Bilinmeyen hata",
          );
        }
      }
    }

    void load();

    return () => {
      active = false;
      controller.abort();
    };
  }, [retry]);

  if (error) {
    return (
      <div className="py-8 text-sm text-red-600">
        Platform analizleri alınamadı: {error}
        <button
          type="button"
          className="ml-4 font-semibold underline"
          onClick={() => {
            setError("");
            setRetry((value) => value + 1);
          }}
        >
          Tekrar Dene
        </button>
      </div>
    );
  }

  if (!data) {
    return (
      <div className="py-12 text-sm text-slate-500">
        Platform analizleri yükleniyor...
      </div>
    );
  }

  const membershipTotal = data.membershipDistribution.reduce(
    (sum, item) => sum + item.count,
    0,
  );

  const engagement = [
    { name: "İhtiyaç aramaları", value: data.engagement.searches },
    { name: "Vitrin ziyaretleri", value: data.engagement.profileViews },
    { name: "Telefon tıklamaları", value: data.engagement.phoneClicks },
    { name: "WhatsApp tıklamaları", value: data.engagement.whatsappClicks },
  ];

  const engagementMax = Math.max(
    1,
    ...engagement.map((item) => item.value),
  );

  const regionMax = Math.max(
    1,
    ...data.regions.map((item) => item.count),
  );

  const operations = [
    {
      name: "Onay bekleyen işletme başvuruları",
      value: pendingApplications,
      href: "/admin/basvurular",
    },
    {
      name: "Onay bekleyen ödemeler",
      value: data.finance.pendingPaymentCount,
      href: "/admin/muhasebe",
    },
    {
      name: "Düzenlenecek faturalar",
      value: data.finance.pendingInvoiceCount,
      href: "/admin/muhasebe",
    },
    {
      name: "Yeni iletişim talepleri",
      value: data.operations.newContactRequests,
      href: "/admin/iletisim-talepleri",
    },
    {
      name: "Eşleşmeyen arama kayıtları",
      value: data.operations.unmatchedSearches,
      href: "/admin/kategori-kutuphanesi",
    },
    {
      name: "30 gün içinde bitecek üyelikler",
      value: data.platform.expiringMemberships,
      href: "/admin/isletmeler",
    },
  ];

  return (
    <div className="space-y-10">

      <div className="flex flex-wrap gap-x-12 gap-y-4 border-b border-slate-200 pb-6">
        <Link href="/admin/kullanicilar">
          <p className="text-sm text-slate-500">Aktif kullanıcı</p>
          <p className="mt-1 text-2xl font-bold text-blue-600">
            {number(data.platform.activeUsers)}
          </p>
        </Link>

        <Link href="/admin/isletmeler">
          <p className="text-sm text-slate-500">Aktif işletme</p>
          <p className="mt-1 text-2xl font-bold text-orange-500">
            {number(data.platform.activeProviders)}
          </p>
        </Link>

        <div>
          <p className="text-sm text-slate-500">Geçerli üyelik</p>
          <p className="mt-1 text-2xl font-bold text-slate-900">
            {number(membershipTotal)}
          </p>
        </div>
      </div>

      <div className="grid gap-10 xl:grid-cols-2">
        <section className="min-w-0">
          <SectionHeading
            title="Üyelik Dağılımı"
            description="Paketlere göre geçerli üyelikler"
            href="/admin/isletmeler"
          />

          {membershipTotal > 0 ? (
            <div className="flex flex-wrap items-center gap-6">
              <div className="relative h-[280px] w-[280px] max-w-full shrink-0">
                <ResponsiveContainer width="100%" height="100%">
                  <PieChart>
                    <Pie
                      data={data.membershipDistribution}
                      dataKey="count"
                      nameKey="name"
                      innerRadius="62%"
                      outerRadius="92%"
                      paddingAngle={3}
                      stroke="none"
                    >
                      {data.membershipDistribution.map((item, index) => (
                        <Cell
                          key={`${item.name}-${index}`}
                          fill={colors[index % colors.length]}
                        />
                      ))}
                    </Pie>
                    <Tooltip />
                  </PieChart>
                </ResponsiveContainer>

                <div className="pointer-events-none absolute inset-0 flex flex-col items-center justify-center">
                  <span className="text-3xl font-bold text-slate-900">
                    {number(membershipTotal)}
                  </span>
                  <span className="text-xs text-slate-500">
                    Üyelik
                  </span>
                </div>
              </div>

              <div className="min-w-[140px] flex-1 space-y-4">
                {data.membershipDistribution.map((item, index) => (
                  <div key={`${item.name}-${index}`}>
                    <div className="flex items-center gap-2 text-sm">
                      <span
                        className="size-3 rounded-full"
                        style={{
                          backgroundColor: colors[index % colors.length],
                        }}
                      />
                      <span className="flex-1 text-slate-600">
                        {item.name}
                      </span>
                      <strong>{number(item.count)}</strong>
                    </div>
                    <p className="mt-1 pl-5 text-xs text-slate-400">
                      %{((item.count / membershipTotal) * 100)
                        .toLocaleString("tr-TR", {
                          maximumFractionDigits: 1,
                        })}
                    </p>
                  </div>
                ))}
              </div>
            </div>
          ) : (
            <p className="text-sm text-slate-500">
              Geçerli üyelik bulunmuyor.
            </p>
          )}
        </section>

        <section className="min-w-0">
          <SectionHeading
            title="Finansal Durum"
            description="Muhasebe işlem ve onay bekleyen tutarlar"
            href="/admin/muhasebe"
          />

          <div className="divide-y divide-slate-200">
            <div className="py-5">
              <p className="text-sm text-slate-500">
                Onay bekleyen ödeme bildirimi
              </p>
              <p className="mt-2 text-3xl font-bold text-amber-600">
                {money(data.finance.pendingPaymentAmount)}
              </p>
              <p className="mt-2 text-sm text-slate-500">
                {number(data.finance.pendingPaymentCount)} ödeme bildirimi
              </p>
            </div>

            <div className="py-5">
              <p className="text-sm text-slate-500">
                Faturası düzenlenecek tutar
              </p>
              <p className="mt-2 text-3xl font-bold text-slate-900">
                {money(data.finance.pendingInvoiceAmount)}
              </p>
              <p className="mt-2 text-sm text-slate-500">
                {number(data.finance.pendingInvoiceCount)} fatura
              </p>
            </div>
          </div>
        </section>
      </div>

      <div className="grid gap-10 border-t border-slate-200 pt-8 xl:grid-cols-2">
        <section className="min-w-0">
          <SectionHeading
            title="Bölgesel Dağılım"
            description="İl ve ilçelere göre aktif işletmeler"
            href="/admin/isletmeler"
          />

          <div className="max-h-[340px] space-y-5 overflow-y-auto pr-2">
            {data.regions.map((item) => (
              <div key={`${item.city}-${item.district}`}>
                <div className="mb-2 flex justify-between gap-3 text-sm">
                  <span className="capitalize text-slate-600">
                    {item.city.replaceAll("-", " ")}
                    {" / "}
                    {item.district.replaceAll("-", " ")}
                  </span>
                  <strong>{number(item.count)}</strong>
                </div>
                <div className="h-2.5 overflow-hidden rounded-full bg-slate-100">
                  <div
                    className="h-full rounded-full bg-blue-500"
                    style={{
                      width: `${item.count / regionMax * 100}%`,
                    }}
                  />
                </div>
              </div>
            ))}
            {!data.regions.length && (
              <p className="text-sm text-slate-500">
                Bölgesel kayıt bulunmuyor.
              </p>
            )}
          </div>
        </section>

        <section className="min-w-0">
          <SectionHeading
            title="Platform Etkileşimleri"
            description="Son 30 günlük kullanıcı hareketleri"
            href="/admin/istatistik"
          />

          <div className="space-y-5">
            {engagement.map((item, index) => (
              <div key={item.name}>
                <div className="mb-2 flex justify-between text-sm">
                  <span className="text-slate-600">
                    {item.name}
                  </span>
                  <strong>{number(item.value)}</strong>
                </div>
                <div className="h-2.5 overflow-hidden rounded-full bg-slate-100">
                  <div
                    className="h-full rounded-full"
                    style={{
                      width: `${item.value / engagementMax * 100}%`,
                      backgroundColor: colors[index],
                    }}
                  />
                </div>
              </div>
            ))}
          </div>
        </section>
      </div>

      <section className="border-t border-slate-200 pt-8">
        <SectionHeading
          title="İşlem Merkezi"
          description="Takip ve müdahale gerektiren kayıtlar"
        />

        <div className="divide-y divide-slate-200">
          {operations.map((item) => (
            <Link
              key={item.name}
              href={item.href}
              className="flex items-center gap-4 py-4 transition hover:bg-slate-50"
            >
              <span
                className={`size-2 rounded-full ${
                  item.value > 0
                    ? "bg-orange-500"
                    : "bg-emerald-500"
                }`}
              />
              <span className="flex-1 text-sm font-medium text-slate-700">
                {item.name}
              </span>
              <strong
                className={`text-lg ${
                  item.value > 0
                    ? "text-orange-600"
                    : "text-slate-400"
                }`}
              >
                {number(item.value)}
              </strong>
              <ArrowUpRight className="size-4 text-slate-400" />
            </Link>
          ))}
        </div>
      </section>
    </div>
  );
}
