"use client";

import { useCallback, useEffect, useState } from "react";
import Link from "next/link";

import { Button } from "@/components/ui/button";
import { adminFetch } from "@/lib/admin-api";
import { apiBaseUrl } from "@/lib/api";

type ApplicationStatus = "pending" | "approved" | "rejected";

type ProviderApplication = {
  id: string;
  businessName: string;
  shortDescription: string;
  categorySlug: string;
  serviceSlug: string;
  citySlug: string;
  districtSlug: string;
  applicantName: string;
  phone: string;
  whatsapp: string | null;
  note: string | null;
    email: string | null;
  additionalServices: string[];
  emailVerified: boolean;
  phoneVerified: boolean;status: ApplicationStatus;
  reviewNote: string | null;
  reviewedAtUtc: string | null;
  createdAtUtc: string;
  updatedAtUtc: string;
  version: number;
};



const statusLabels: Record<ApplicationStatus, string> = {
  pending: "Bekliyor",
  approved: "Onaylandı",
  rejected: "Reddedildi",
};

export default function AdminApplicationsPage() {
  const [applications, setApplications] = useState<ProviderApplication[]>([]);
  const [loading, setLoading] = useState(true);
  const [selectedStatus, setSelectedStatus] = useState<ApplicationStatus>("pending");
  const [error, setError] = useState("");

  const loadApplications = useCallback(async () => {
    setLoading(true);
    setError("");

    try {
      const response = await adminFetch(`${apiBaseUrl}/api/admin/provider-applications?status=${selectedStatus}`, {
        cache: "no-store",
      });

      if (!response.ok) {
        throw new Error("Başvurular alınamadı.");
      }

      const data = (await response.json()) as ProviderApplication[];
      setApplications(data);
    } catch {
      setError(
        "Admin başvuruları yüklenemedi. Backend bağlantısını ve yönetici oturumunu kontrol edin.",
      );
    } finally {
      setLoading(false);
    }
  }, [selectedStatus]);

  useEffect(() => {
    const timer = window.setTimeout(() => {
      void loadApplications();
    }, 0);

    return () => window.clearTimeout(timer);
  }, [loadApplications]);


  return (
    <>
      <section className="section-shell py-10 sm:py-14">
        <div className="mb-6 flex flex-wrap gap-2">
          {([
            ["pending", "Bekleyenler"],
            ["approved", "Onaylananlar"],
            ["rejected", "Reddedilenler"],
          ] as const).map(([status, label]) => (
            <Button
              key={status}
              type="button"
              variant={selectedStatus === status ? "default" : "outline"}
              disabled={loading || selectedStatus === status}
              onClick={() => {
                setApplications([]);
                setLoading(true);
                setSelectedStatus(status);
              }}
              aria-pressed={selectedStatus === status}
            >
              {label}
            </Button>
          ))}
        </div>


        {error && (
          <div className="mb-5 rounded-xl border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">
            {error}
          </div>
        )}

        {loading && (
          <div className="space-y-4">
            {Array.from({ length: 3 }).map((_, index) => (
              <div
                key={index}
                className="h-52 animate-pulse rounded-2xl border border-border bg-card"
              />
            ))}
          </div>
        )}

        {!loading && applications.length === 0 && (
          <div className="rounded-2xl border border-border bg-card p-8 text-center shadow-soft">
            <h2 className="font-display text-xl font-semibold">
              {selectedStatus === "pending" ? "Bekleyen başvuru yok" : selectedStatus === "approved" ? "Onaylanan başvuru yok" : "Reddedilen başvuru yok"}
            </h2>
          </div>
        )}

        {!loading && applications.length > 0 && (
          <div className="space-y-4">
            {applications.map((application) => (
              <article
                key={application.id}
                className="rounded-2xl border border-border bg-card p-5 shadow-soft sm:p-6"
              >
                <div className="flex flex-col justify-between gap-4 lg:flex-row">
                  <div className="min-w-0">
                    <div className="flex flex-wrap items-center gap-2">
                      <h2 className="font-display text-xl font-semibold">
                        {application.businessName}
                      </h2>
                      <span className="rounded-full border border-border bg-muted px-2.5 py-1 text-xs font-medium">
                        {statusLabels[application.status]}
                      </span>
                    </div>

                    <p className="mt-2 text-sm leading-6 text-muted-foreground">
                      {application.shortDescription}
                    </p>

                    <div className="mt-4 grid gap-2 text-sm text-muted-foreground sm:grid-cols-2 lg:grid-cols-3">
                      <div>
                        <strong className="text-foreground">Kategori:</strong>{" "}
                        {application.categorySlug}
                      </div>
                      <div>
                        <strong className="text-foreground">Hizmet:</strong>{" "}
                        {application.serviceSlug}
                      </div>
                      <div>
                        <strong className="text-foreground">Konum:</strong>{" "}
                        {application.citySlug} / {application.districtSlug}
                      </div>
                      <div>
                        <strong className="text-foreground">Yetkili:</strong>{" "}
                        {application.applicantName}
                      </div>
                      <div>
                        <strong className="text-foreground">Telefon:</strong>{" "}
                        {application.phone}
                      </div>
                      <div>
                        <strong className="text-foreground">E-posta:</strong>{" "}
                        {application.email ?? "-"}
                      </div>
                      <div>
                        <strong className="text-foreground">Ek hizmet:</strong>{" "}
                        {application.additionalServices?.length
                          ? application.additionalServices.join(", ")
                          : "-"}
                      </div>
                      <div>
                        <strong className="text-foreground">Doğrulama:</strong>{" "}
                        E-posta {application.emailVerified ? "✓" : "—"} / Telefon{" "}
                        {application.phoneVerified ? "✓" : "—"}
                      </div>
                      <div>
                        <strong className="text-foreground">Tarih:</strong>{" "}
                        {new Date(application.createdAtUtc).toLocaleString("tr-TR")}
                      </div>
                    </div>

                    {application.note && (
                      <p className="mt-4 rounded-xl bg-muted/60 p-3 text-sm leading-6">
                        {application.note}
                      </p>
                    )}

                    {application.reviewNote && (
                      <p className="mt-3 text-sm text-muted-foreground">
                        <strong className="text-foreground">İnceleme notu:</strong>{" "}
                        {application.reviewNote}
                      </p>
                    )}
                  </div>

                  <div className="flex shrink-0">
                    <Button asChild>
                      <Link href={`/admin/basvurular/${application.id}?status=${application.status}`}>
                        {application.status === "pending" ? "Başvuruyu İncele" : "Detayları Gör"}
                      </Link>
                    </Button>
                  </div>
                </div>
              </article>
            ))}
          </div>
        )}
      </section>
    </>
  );
}