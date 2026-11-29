"use client";

import { useId } from "react";
import {
  AreaChart,
  Area,
  XAxis,
  YAxis,
  CartesianGrid,
  Tooltip,
  ResponsiveContainer,
} from "recharts";

export type GrowthPoint = {
  date: string;
  users: number;
  providers: number;
  revenue: number;
};

type Props = {
  title: string;
  metric: "users" | "providers" | "revenue";
  color: string;
  total: number;
  current: number;
  previous: number | null;
  growthPercent: number | null;
  points: GrowthPoint[];
};

export default function DashboardGrowthChart({
  title,
  metric,
  color,
  total,
  current,
  previous,
  growthPercent,
  points,
}: Props) {
  const gradientId = useId().replace(/:/g, "");

  const formatValue = (value: number) =>
    new Intl.NumberFormat("tr-TR", {
      ...(metric === "revenue"
        ? { style: "currency", currency: "TRY" }
        : {}),
      maximumFractionDigits: 2,
    }).format(value);

  const formatDate = (value: string) =>
    new Date(`${value}T12:00:00`).toLocaleDateString("tr-TR", {
      day: "numeric",
      month: "short",
    });

  return (
    <section className="min-w-0 py-4">
      <div className="flex items-center gap-2">
        <span
          className="h-2.5 w-2.5 rounded-full"
          style={{ backgroundColor: color }}
        />
        <h2 className="text-lg font-semibold text-slate-700">
          {title}
        </h2>
      </div>

      <div className="mt-3 flex flex-wrap items-center gap-3">
        <span className="text-4xl font-bold tracking-tight text-slate-900">
          {formatValue(total)}
        </span>

        {growthPercent !== null && (
          <span
            className={`text-sm font-semibold ${
              growthPercent >= 0
                ? "text-emerald-600"
                : "text-red-600"
            }`}
          >
            {growthPercent >= 0 ? "↗ +" : "↘ "}
            {growthPercent.toLocaleString("tr-TR")}%
          </span>
        )}
      </div>

      <p className="mt-2 text-sm text-slate-500">
        Seçilen dönem:{" "}
        <strong className="font-semibold text-slate-700">
          {formatValue(current)}
        </strong>
      </p>

      <div className="mt-1 min-h-5 text-xs text-slate-400">
        {previous !== null
          ? `Önceki eşit süre: ${formatValue(previous)}`
          : "Tüm zamanların verileri"}
      </div>

      <div className="mt-6 h-[280px] w-full">
        <ResponsiveContainer width="100%" height="100%">
          <AreaChart
            data={points}
            margin={{ top: 10, right: 12, bottom: 0, left: 0 }}
          >
            <defs>
              <linearGradient
                id={gradientId}
                x1="0"
                y1="0"
                x2="0"
                y2="1"
              >
                <stop offset="0%" stopColor={color} stopOpacity={0.22} />
                <stop offset="100%" stopColor={color} stopOpacity={0.01} />
              </linearGradient>
            </defs>

            <CartesianGrid
              vertical={false}
              stroke="#e2e8f0"
              strokeDasharray="4 5"
            />

            <XAxis
              dataKey="date"
              tickFormatter={formatDate}
              axisLine={false}
              tickLine={false}
              tick={{ fontSize: 12, fill: "#475569" }}
              minTickGap={24}
              tickMargin={12}
            />

            <YAxis
              axisLine={false}
              tickLine={false}
              allowDecimals={metric === "revenue"}
              tick={{ fontSize: 12, fill: "#475569" }}
              width={metric === "revenue" ? 85 : 40}
              tickFormatter={(value) =>
                new Intl.NumberFormat("tr-TR", {
                  maximumFractionDigits: 0,
                  ...(metric === "revenue"
                    ? { style: "currency", currency: "TRY" }
                    : {}),
                }).format(value)
              }
            />

            <Tooltip
              labelFormatter={(value) => formatDate(String(value))}
              formatter={(value) => [
                formatValue(Number(value)),
                title,
              ]}
              contentStyle={{
                borderRadius: 10,
                border: "1px solid #e2e8f0",
                fontSize: 13,
                boxShadow: "0 4px 16px rgba(15,23,42,0.08)",
              }}
            />

            <Area
              type="linear"
              dataKey={metric}
              stroke={color}
              strokeWidth={3}
              fill={`url(#${gradientId})`}
              activeDot={{ r: 5, strokeWidth: 2, fill: color }}
              animationDuration={650}
            />
          </AreaChart>
        </ResponsiveContainer>
      </div>
    </section>
  );
}
