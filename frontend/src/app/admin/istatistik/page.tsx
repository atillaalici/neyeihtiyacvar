"use client";

import { useEffect, useState } from "react";
import Link from "next/link";
import {
  AreaChart,
  Area,
  BarChart,
  Bar,
  PieChart,
  Pie,
  Cell,
  CartesianGrid,
  XAxis,
  YAxis,
  Tooltip,
  ResponsiveContainer,
} from "recharts";


import { apiBaseUrl } from "@/lib/api";
import {
  clearAuth,
  getAccessToken,
} from "@/lib/auth";

type Period = "weekly" | "monthly" | "quarterly" | "halfyearly" | "yearly" | "total";

type AnalyticsPoint = {
  date: string;
  searches: number;
  profileViews: number;
  phoneClicks: number;
  whatsappClicks: number;
};

type AnalyticsResponse = {
  period: Period;
  startUtc: string | null;
  endUtc: string;
  generatedAtUtc: string;
  series: AnalyticsPoint[];
  totals: {
    searches: number;
    profileViews: number;
    phoneClicks: number;
    whatsappClicks: number;
    totalContactClicks: number;
  };
  topSearches: {
    term: string;
    count: number;
  }[];
  topProviders: {
    providerId: string;
    businessName: string;
    slug: string | null;
    profileViews: number;
    phoneClicks: number;
    whatsappClicks: number;
    totalContactClicks: number;
  }[];
};

const periodOptions: {
  key: Period;
  label: string;
}[] = [
  { key: "weekly", label: "Haftalık" },
  { key: "monthly", label: "Aylık" },
  { key: "quarterly", label: "3 Aylık" },
  { key: "halfyearly", label: "6 Aylık" },
  { key: "yearly", label: "Yıllık" },
  { key: "total", label: "Toplam" },
];

function number(value: number) {
  return new Intl.NumberFormat("tr-TR").format(value);
}

export default function AdminAnalyticsPage() {
  const [period, setPeriod] = useState<Period>("weekly");
  const [data, setData] = useState<AnalyticsResponse | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  useEffect(() => {
    let active = true;

    async function load() {
      const token = getAccessToken();

      if (!token) {
        window.location.href = "/giris";
        return;
      }

      setLoading(true);
      setError("");

      try {
        const response = await fetch(
          `${apiBaseUrl}/api/admin/analytics?period=${period}`,
          {
            headers: {
              Authorization: `Bearer ${token}`,
            },
            cache: "no-store",
          },
        );

        if (response.status === 401) {
          clearAuth();
          window.location.href = "/giris";
          return;
        }

        if (response.status === 403) {
          setError("Bu raporu görüntülemek için admin yetkisi gerekli.");
          return;
        }

        if (!response.ok) {
          throw new Error();
        }

        const result = (await response.json()) as AnalyticsResponse;

        if (active) {
          setData(result);
        }
      } catch {
        if (active) {
          setError("İstatistik verileri alınamadı.");
        }
      } finally {
        if (active) {
          setLoading(false);
        }
      }
    }

    void load();

    return () => {
      active = false;
    };
  }, [period]);

  const metrics = [
    { key: "searches", label: "Aramalar", color: "#2563eb" },
    { key: "profileViews", label: "Profil Görüntülenmeleri", color: "#7c3aed" },
    { key: "phoneClicks", label: "Telefon Tıklamaları", color: "#ea580c" },
    { key: "whatsappClicks", label: "WhatsApp Tıklamaları", color: "#059669" },
  ] as const;

  const series = data?.series ?? [];

  const channels = [
    { name: "Telefon", value: data?.totals.phoneClicks ?? 0, color: "#ea580c" },
    { name: "WhatsApp", value: data?.totals.whatsappClicks ?? 0, color: "#059669" },
  ];

  const dateLabel = (value: string) =>
    new Date(value + "T12:00:00").toLocaleDateString("tr-TR", {
      day: "numeric",
      month: "short",
      ...(period === "total" || period === "yearly" ? { year: "2-digit" } : {}),
    });

  const maxSearch = Math.max(1, ...(data?.topSearches.map(x => x.count) ?? []));
  const maxContact = Math.max(1, ...(data?.topProviders.map(x => x.totalContactClicks) ?? []));

  return (
    <div className="w-full min-w-0 px-4 py-6 sm:px-8">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h2 className="text-2xl font-bold text-[#102c50]">Platform Hareketleri</h2>
          <p className="mt-1 text-sm text-muted-foreground">
            Arama, görüntülenme ve iletişim performansı
          </p>
        </div>

        <div className="flex flex-wrap gap-2">
          {periodOptions.map(item => (
            <button
              key={item.key}
              type="button"
              aria-pressed={period === item.key}
              onClick={() => setPeriod(item.key)}
              className={`rounded-lg px-4 py-2 text-sm font-semibold transition ${
                period === item.key
                  ? "bg-[#102c50] text-white"
                  : "bg-slate-100 text-slate-600 hover:bg-slate-200"
              }`}
            >
              {item.label}
            </button>
          ))}
        </div>
      </div>

      {error ? (
        <div role="alert" className="mt-6 rounded-lg bg-red-50 p-4 text-red-700">
          {error}
        </div>
      ) : loading ? (
        <div className="mt-8 grid gap-8 lg:grid-cols-2">
          {Array.from({ length: 4 }).map((_, i) => (
            <div key={i} className="h-80 animate-pulse rounded-xl bg-slate-100" />
          ))}
        </div>
      ) : data ? (
        <>
          <div className="mt-8 grid gap-x-8 gap-y-10 lg:grid-cols-2">
            {metrics.map(metric => (
              <section key={metric.key} className="min-w-0">
                <h3 className="text-lg font-semibold text-slate-700">
                  {metric.label}
                </h3>

                <div className="mt-2 text-4xl font-bold" style={{ color: metric.color }}>
                  {number(data.totals[metric.key])}
                </div>

                <div className="mt-5 h-[280px] min-w-0">
                  <ResponsiveContainer width="100%" height="100%">
                    <AreaChart data={series} margin={{ top: 10, right: 15, bottom: 5, left: 0 }}>
                      <defs>
                        <linearGradient id={`analytics-${metric.key}`} x1="0" y1="0" x2="0" y2="1">
                          <stop offset="0%" stopColor={metric.color} stopOpacity={0.22} />
                          <stop offset="100%" stopColor={metric.color} stopOpacity={0.01} />
                        </linearGradient>
                      </defs>

                      <CartesianGrid vertical={false} stroke="#e2e8f0" strokeDasharray="4 4" />
                      <XAxis
                        dataKey="date"
                        tickFormatter={dateLabel}
                        tick={{ fontSize: 12, fill: "#64748b" }}
                        tickLine={false}
                        axisLine={false}
                        minTickGap={25}
                      />
                      <YAxis
                        allowDecimals={false}
                        domain={[0, (max: number) => Math.max(1, max)]}
                        tick={{ fontSize: 12, fill: "#64748b" }}
                        tickLine={false}
                        axisLine={false}
                        width={45}
                      />
                      <Tooltip
                        labelFormatter={value => dateLabel(String(value))}
                        contentStyle={{ borderRadius: 10, borderColor: "#e2e8f0" }}
                      />
                      <Area
                        type="linear"
                        dataKey={metric.key}
                        name={metric.label}
                        stroke={metric.color}
                        strokeWidth={3}
                        fill={`url(#analytics-${metric.key})`}
                        dot={series.length === 1}
                        activeDot={{ r: 5 }}
                      />
                    </AreaChart>
                  </ResponsiveContainer>
                </div>
              </section>
            ))}
          </div>

          <div className="mt-10 grid gap-10 border-t border-slate-200 pt-8 xl:grid-cols-2">

            <section className="min-w-0">
              <h2 className="text-xl font-bold text-[#102c50]">
                En Çok Aranan Hizmetler
              </h2>
              <p className="mt-1 text-sm text-muted-foreground">
                Seçili dönemdeki ilk 10 arama
              </p>

              {data.topSearches.length === 0 ? (
                <div className="flex min-h-[260px] items-center justify-center text-sm text-slate-400">
                  Bu dönemde arama kaydı bulunmuyor.
                </div>
              ) : (
                <div className="mt-6 space-y-5">
                  {data.topSearches.map((item, index) => (
                    <div key={item.term}>
                      <div className="flex justify-between gap-4 text-sm">
                        <span className="min-w-0 break-words font-medium">
                          {index + 1}. {item.term}
                        </span>
                        <strong>{number(item.count)}</strong>
                      </div>
                      <div className="mt-2 h-3 overflow-hidden rounded-full bg-slate-100">
                        <div
                          className="h-full rounded-full bg-blue-600"
                          style={{ width: `${item.count / maxSearch * 100}%` }}
                        />
                      </div>
                    </div>
                  ))}
                </div>
              )}
            </section>

            <section className="min-w-0">
              <h2 className="text-xl font-bold text-[#102c50]">
                İletişim Kanalı Dağılımı
              </h2>
              <p className="mt-1 text-sm text-muted-foreground">
                Telefon ve WhatsApp tıklamalarının dağılımı
              </p>

              <div className="relative mx-auto mt-4 h-[280px] w-full max-w-[340px]">
                <ResponsiveContainer width="100%" height="100%">
                  <PieChart>
                    <Pie
                      data={data.totals.totalContactClicks > 0
                        ? channels
                        : [{ name: "Kayıt yok", value: 1, color: "#e2e8f0" }]}
                      dataKey="value"
                      nameKey="name"
                      innerRadius="65%"
                      outerRadius="92%"
                      stroke="none"
                    >
                      {(data.totals.totalContactClicks > 0
                        ? channels
                        : [{ color: "#e2e8f0" }]).map((item, i) => (
                        <Cell key={i} fill={item.color} />
                      ))}
                    </Pie>
                    {data.totals.totalContactClicks > 0 && <Tooltip />}
                  </PieChart>
                </ResponsiveContainer>

                <div className="pointer-events-none absolute inset-0 flex flex-col items-center justify-center">
                  <strong className="text-4xl text-[#102c50]">
                    {number(data.totals.totalContactClicks)}
                  </strong>
                  <span className="text-sm text-slate-500">Toplam İletişim</span>
                </div>
              </div>

              <div className="mt-5 space-y-4">
                {channels.map(channel => (
                  <div key={channel.name} className="flex items-center justify-between">
                    <div className="flex items-center gap-3">
                      <span className="h-3 w-3 rounded-full" style={{ background: channel.color }} />
                      <span className="font-medium">{channel.name}</span>
                    </div>
                    <div className="flex items-center gap-4">
                      <strong>{number(channel.value)}</strong>
                      <span className="w-14 text-right text-sm text-slate-500">
                        %{data.totals.totalContactClicks
                          ? Math.round(channel.value / data.totals.totalContactClicks * 100)
                          : 0}
                      </span>
                    </div>
                  </div>
                ))}
              </div>
            </section>
          </div>

          <section className="mt-10 border-t border-slate-200 pt-8">
            <h2 className="text-xl font-bold text-[#102c50]">
              En Çok İletişim Alan İşletmeler
            </h2>
            <p className="mt-1 text-sm text-muted-foreground">
              Telefon ve WhatsApp toplamına göre ilk 10 işletme
            </p>

            {data.topProviders.length === 0 ? (
              <div className="py-16 text-center text-sm text-slate-400">
                Bu dönemde işletme etkileşimi bulunmuyor.
              </div>
            ) : (
              <div className="mt-6 divide-y divide-slate-200">
                {data.topProviders.map((item, index) => (
                  <div key={item.providerId} className="py-5">
                    <div className="flex flex-wrap items-center justify-between gap-3">
                      <div>
                        <h3 className="font-semibold text-[#102c50]">
                          {index + 1}. {item.businessName}
                        </h3>
                        <p className="mt-1 text-sm text-slate-500">
                          Görüntülenme: {number(item.profileViews)} · Telefon: {number(item.phoneClicks)} · WhatsApp: {number(item.whatsappClicks)}
                        </p>
                      </div>

                      <div className="flex items-center gap-4">
                        <strong className="text-xl">{number(item.totalContactClicks)}</strong>
                        {item.slug && (
                          <Link
                            href={`/isletme/${item.slug}`}
                            target="_blank"
                            rel="noopener noreferrer"
                            className="text-sm font-semibold text-blue-600 hover:underline"
                          >
                            Profili Gör
                          </Link>
                        )}
                      </div>
                    </div>

                    <div className="mt-3 flex h-3 overflow-hidden rounded-full bg-slate-100">
                      <div className="bg-orange-500" style={{ width: `${item.phoneClicks / maxContact * 100}%` }} />
                      <div className="bg-emerald-600" style={{ width: `${item.whatsappClicks / maxContact * 100}%` }} />
                    </div>
                  </div>
                ))}
              </div>
            )}
          </section>

          <div className="mt-8 border-t border-slate-200 pt-4 text-xs text-slate-500">
            Son güncelleme: {new Date(data.generatedAtUtc).toLocaleString("tr-TR", { timeZone: "Europe/Istanbul" })}
          </div>
        </>
      ) : null}
    </div>
  );
}
