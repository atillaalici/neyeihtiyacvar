"use client";

import { useEffect, useState } from "react";
import DashboardGrowthChart, {
  type GrowthPoint,
} from "./DashboardGrowthChart";
import { adminFetch } from "@/lib/admin-api";
import { apiBaseUrl } from "@/lib/api";

const periods = [
  { value: "monthly", label: "1 Ay" },
  { value: "quarterly", label: "3 Ay" },
  { value: "halfyearly", label: "6 Ay" },
  { value: "yearly", label: "1 Yıl" },
  { value: "total", label: "Tümü" },
] as const;

type Period = (typeof periods)[number]["value"];

type Metric = {
  total: number;
  current: number;
  previous: number | null;
  growthPercent: number | null;
};

type GrowthData = {
  period: Period;
  startUtc: string;
  endUtc: string;
  users: Metric;
  providers: Metric;
  revenue: Metric;
  points: GrowthPoint[];
};

export default function DashboardGrowthSection() {
  const [period, setPeriod] = useState<Period>("monthly");
  const [data, setData] = useState<GrowthData | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [retry, setRetry] = useState(0);

  useEffect(() => {
    let active = true;
    const controller = new AbortController();

    async function load() {
      setLoading(true);
      setError("");
      setData(null);

      try {
        const response = await adminFetch(
          `${apiBaseUrl}/api/admin/dashboard/growth?period=${period}`,
          {
            cache: "no-store",
            signal: controller.signal,
          },
        );

        if (!response.ok) {
          throw new Error(`HTTP ${response.status}`);
        }

        const result = (await response.json()) as GrowthData;

        if (active) setData(result);
      } catch (err) {
        if (active) {
          setError(
            `Büyüme verileri alınamadı. ${
              err instanceof Error ? err.message : ""
            }`,
          );
        }
      } finally {
        if (active) setLoading(false);
      }
    }

    void load();

    return () => {
      active = false;
      controller.abort();
    };
  }, [period, retry]);

  return (
    <section className="border-b border-slate-200 pb-8">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h2 className="text-xl font-bold tracking-tight text-slate-900">
            Platform Büyüme Analizi
          </h2>
          <p className="mt-1 text-sm text-slate-500">
            Kullanıcı kazanımı, işletme kazanımı ve tahsilat performansı
          </p>
        </div>

        <div className="flex flex-wrap gap-1 rounded-lg bg-slate-100 p-1">
          {periods.map((item) => (
            <button
              key={item.value}
              type="button"
              aria-pressed={period === item.value}
              onClick={() => setPeriod(item.value)}
              className={`rounded-md px-4 py-2 text-sm font-semibold transition ${
                period === item.value
                  ? "bg-slate-900 text-white"
                  : "text-slate-500 hover:bg-white hover:text-slate-900"
              }`}
            >
              {item.label}
            </button>
          ))}
        </div>
      </div>

      {error ? (
        <div className="mt-6 flex flex-wrap items-center gap-4 text-sm text-red-600">
          <span>{error}</span>
          <button
            type="button"
            onClick={() => setRetry((value) => value + 1)}
            className="font-semibold underline"
          >
            Tekrar Dene
          </button>
        </div>
      ) : loading || !data ? (
        <div className="mt-8 grid gap-8 lg:grid-cols-3">
          {[0, 1, 2].map((index) => (
            <div
              key={index}
              className="h-[350px] animate-pulse bg-slate-100"
            />
          ))}
        </div>
      ) : (
        <>
          <div className="mt-6 grid grid-cols-1 gap-8 lg:grid-cols-3">
            <DashboardGrowthChart
              title="Kullanıcı Büyümesi"
              metric="users"
              color="#2563eb"
              {...data.users}
              points={data.points}
            />

            <DashboardGrowthChart
              title="İşletme Büyümesi"
              metric="providers"
              color="#f97316"
              {...data.providers}
              points={data.points}
            />

            <DashboardGrowthChart
              title="Gelir Büyümesi"
              metric="revenue"
              color="#059669"
              {...data.revenue}
              points={data.points}
            />
          </div>

          <div className="mt-3 flex flex-wrap justify-between gap-2 text-xs text-slate-500">
            <span>
              {new Date(data.startUtc).toLocaleDateString("tr-TR", {
                timeZone: "Europe/Istanbul",
              })}
              {" — "}
              {new Date(data.endUtc).toLocaleDateString("tr-TR", {
                timeZone: "Europe/Istanbul",
              })}
            </span>
            <span>
              Gelir: Onaylanan brüt tahsilatlar · Net kâr değildir.
            </span>
          </div>
        </>
      )}
    </section>
  );
}
