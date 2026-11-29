"use client";

import { useEffect, useState } from "react";
import Link from "next/link";

import { adminFetch } from "@/lib/admin-api";
import { apiBaseUrl } from "@/lib/api";
import DashboardGrowthSection from "@/components/admin/DashboardGrowthSection";
import DashboardOverview from "@/components/admin/DashboardOverview";

type NeedStatus =
  | "open"
  | "offerreceived"
  | "completed"
  | "cancelled";

type ApplicationStatus =
  | "pending"
  | "approved"
  | "rejected";

type DashboardData = {
  totalNeeds: number;
  openNeeds: number;
  offerReceivedNeeds: number;
  completedNeeds: number;
  cancelledNeeds: number;
  pendingApplications: number;
  approvedApplications: number;
  totalUsers: number;
  activeUsers: number;
  totalProviders: number;
  publishedProviders: number;
  totalOffers: number;
  pendingOffers: number;
  totalReviews: number;
  recentNeeds: Array<{
    id: string;
    title: string;
    city: string;
    district: string;
    status: NeedStatus;
    createdAtUtc: string;
  }>;
  recentApplications: Array<{
    id: string;
    businessName: string;
    citySlug: string;
    districtSlug: string;
    status: ApplicationStatus;
    createdAtUtc: string;
  }>;
};

const needStatusLabels: Record<NeedStatus, string> = {
  open: "Açık",
  offerreceived: "Teklif Alındı",
  completed: "Sonuçlandı",
  cancelled: "İptal Edildi",
};

const applicationStatusLabels: Record<ApplicationStatus, string> = {
  pending: "Bekliyor",
  approved: "Onaylandı",
  rejected: "Reddedildi",
};

export default function AdminDashboardPage() {
  const [data, setData] = useState<DashboardData | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  useEffect(() => {
    let active = true;

    async function load() {
      setLoading(true);
      setError("");

      try {
        const response = await adminFetch(
          `${apiBaseUrl}/api/admin/dashboard`,
          { cache: "no-store" },
        );

        if (!response.ok) {
          throw new Error("Yönetim özeti alınamadı.");
        }

        if (active) {
          setData((await response.json()) as DashboardData);
        }
      } catch {
        if (active) {
          setError(
            "Yönetim paneli verileri alınamadı.",
          );
        }
      } finally {
        if (active) setLoading(false);
      }
    }

    void load();

    return () => {
      active = false;
    };
  }, []);

  return (
    <>

      <section className="w-full px-4 py-6 sm:px-8">
        <div className="mb-8">
          <DashboardGrowthSection />
        </div>
        {error && (
          <div className="mb-6 rounded-xl border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">
            {error}
          </div>
        )}

        {loading ? (
          <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
            {Array.from({ length: 8 }).map((_, index) => (
              <div
                key={index}
                className="h-32 animate-pulse rounded-2xl border border-border bg-card"
              />
            ))}
          </div>
        ) : data ? (
          <>
            <DashboardOverview
              pendingApplications={data.pendingApplications}
            />

            <div className="mt-8 grid gap-6 xl:grid-cols-2">
              <div className="min-w-0 border-t border-slate-200 pt-6">
                <div className="flex items-center justify-between gap-3">
                  <div>
                    <h2 className="font-display text-xl font-semibold">
                      Son İhtiyaç Talepleri
                    </h2>
                    <p className="mt-1 text-sm text-muted-foreground">
                      Sisteme en son eklenen talepler.
                    </p>
                  </div>

                  <Link
                    href="/admin/talepler"
                    className="text-sm font-medium text-primary hover:underline"
                  >
                    Tümünü Gör
                  </Link>
                </div>

                <div className="mt-5 space-y-3">
                  {data.recentNeeds.map((need) => (
                    <Link
                      key={need.id}
                      href={`/admin/talepler/${need.id}`}
                      className="block border-b border-slate-200 px-2 py-4 transition hover:bg-slate-100"
                    >
                      <div className="flex items-start justify-between gap-3">
                        <div className="min-w-0">
                          <div className="truncate font-medium">
                            {need.title}
                          </div>
                          <div className="mt-1 text-sm text-muted-foreground">
                            {need.city} / {need.district}
                          </div>
                        </div>

                        <span className="shrink-0 rounded-full border border-border px-2.5 py-1 text-xs">
                          {needStatusLabels[need.status]}
                        </span>
                      </div>

                      <div className="mt-2 text-xs text-muted-foreground">
                        {new Date(need.createdAtUtc).toLocaleString("tr-TR")}
                      </div>
                    </Link>
                  ))}
                </div>
              </div>

              <div className="min-w-0 border-t border-slate-200 pt-6">
                <div className="flex items-center justify-between gap-3">
                  <div>
                    <h2 className="font-display text-xl font-semibold">
                      Son İşletme Başvuruları
                    </h2>
                    <p className="mt-1 text-sm text-muted-foreground">
                      En son gelen işletme başvuruları.
                    </p>
                  </div>

                  <Link
                    href="/admin/basvurular"
                    className="text-sm font-medium text-primary hover:underline"
                  >
                    Tümünü Gör
                  </Link>
                </div>

                <div className="mt-5 space-y-3">
                  {data.recentApplications.map((application) => (
                    <Link
                      key={application.id}
                      href="/admin/basvurular"
                      className="block border-b border-slate-200 px-2 py-4 transition hover:bg-slate-100"
                    >
                      <div className="flex items-start justify-between gap-3">
                        <div className="min-w-0">
                          <div className="truncate font-medium">
                            {application.businessName}
                          </div>
                          <div className="mt-1 text-sm text-muted-foreground">
                            {application.citySlug} / {application.districtSlug}
                          </div>
                        </div>

                        <span className="shrink-0 rounded-full border border-border px-2.5 py-1 text-xs">
                          {applicationStatusLabels[application.status]}
                        </span>
                      </div>

                      <div className="mt-2 text-xs text-muted-foreground">
                        {new Date(application.createdAtUtc).toLocaleString("tr-TR")}
                      </div>
                    </Link>
                  ))}
                </div>
              </div>
            </div>


          </>
        ) : null}
      </section>
    </>
  );
}
