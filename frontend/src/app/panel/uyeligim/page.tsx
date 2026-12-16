"use client";

import { useEffect, useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { CalendarDays, Clock3, CreditCard, MessageSquareText } from "lucide-react";

import { BusinessSidebar } from "@/components/panel/BusinessSidebar";
import { SiteLayout } from "@/components/site/SiteLayout";
import { apiBaseUrl } from "@/lib/api";
import { clearAuth, getAccessToken, getStoredUser } from "@/lib/auth";

type MembershipSummary = {
  membershipId: string;
  currentPlan: {
    id: string;
    code: string;
    name: string;
    annualPrice: number;
    serviceLimit: number;
    sortOrder: number;
  };
  startsAtUtc: string;
  expiresAtUtc: string;
};

type RenewalOptions = {
  canRenew: boolean;
  hasPendingOrder: boolean;
  hasScheduledRenewal: boolean;
  scheduledExpiresAtUtc?: string | null;
  renewal: {
    annualPrice: number;
    effectiveAnnualPrice: number;
    campaignName?: string | null;
    campaignDiscountPercent: number;
    startsAtUtc: string;
    expiresAtUtc: string;
    isEarlyRenewal: boolean;
  };
};



type UpgradeOption = {
  id: string;
  code: string;
  name: string;
  annualPrice: number;
  payableAmount: number;
  currentPayableAmount?: number;
  futurePayableAmount?: number;
  hasFuturePeriod?: boolean;
  creditAmount: number;
  serviceLimit: number;
  remainingDays: number;
  startsNewPeriod: boolean;
};

type UpgradeOptions = {
  canUpgrade: boolean;
  hasPendingOrder?: boolean;
  isFreeMembership?: boolean;
  message?: string;
  options: UpgradeOption[];
};

function formatPrice(value: number) {
  return value.toLocaleString("tr-TR", {
    style: "currency",
    currency: "TRY",
  });
}

type ProviderProfile = {
  slug: string;
  businessName: string;
};

function formatDate(value: string) {
  const date = new Date(value);
  return Number.isNaN(date.getTime())
    ? "—"
    : date.toLocaleDateString("tr-TR", {
        day: "2-digit",
        month: "long",
        year: "numeric",
      });
}

function remainingDays(value: string) {
  const end = new Date(value).getTime();
  if (Number.isNaN(end)) return null;
  return Math.max(0, Math.ceil((end - Date.now()) / 86400000));
}

export default function MembershipPanelPage() {
  const router = useRouter();
  const [profile, setProfile] = useState<ProviderProfile | null>(null);
  const [membership, setMembership] = useState<MembershipSummary | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [upgrades, setUpgrades] = useState<UpgradeOptions | null>(null);
  const [upgradeError, setUpgradeError] = useState("");
  const [upgradeLoading, setUpgradeLoading] = useState(true);
  const [renewal, setRenewal] = useState<RenewalOptions | null>(null);
  const [renewalLoading, setRenewalLoading] = useState(true);
  const [renewalError, setRenewalError] = useState("");

  useEffect(() => {
    if (!membership) return;

    const controller = new AbortController();
    async function loadRenewal() {
      try {
        const response = await fetch(
          `${apiBaseUrl}/api/membership-renewals/options`,
          {
            headers: {
              Authorization: `Bearer ${getAccessToken()}`,
            },
            cache: "no-store",
            signal: controller.signal,
          }
        );

        const data = await response.json();
        if (!response.ok)
          throw new Error(data.message || "Yenileme bilgileri alınamadı.");

        if (!controller.signal.aborted)
          setRenewal(data as RenewalOptions);
      } catch (error) {
        if (!controller.signal.aborted)
          setRenewalError(error instanceof Error
            ? error.message : "Yenileme bilgileri yüklenemedi.");
      } finally {
        if (!controller.signal.aborted)
          setRenewalLoading(false);
      }
    }

    void loadRenewal();
    return () => controller.abort();
  }, [membership]);


  useEffect(() => {
    if (!membership || remainingDays(membership.expiresAtUtc) === 0) return;

    const controller = new AbortController();
    const token = getAccessToken();

    async function loadUpgrades() {
      try {
        const response = await fetch(
          `${apiBaseUrl}/api/membership-upgrades/options`,
          {
            headers: { Authorization: `Bearer ${token}` },
            cache: "no-store",
            signal: controller.signal,
          }
        );

        const data = await response.json();

        if (controller.signal.aborted) return;

        if (!response.ok) {
          setUpgradeError(data.message || "Paket seçenekleri alınamadı.");
          return;
        }

        setUpgrades(data as UpgradeOptions);
      } catch {
        if (!controller.signal.aborted)
          setUpgradeError("Paket seçenekleri yüklenemedi.");
      } finally {
        if (!controller.signal.aborted)
          setUpgradeLoading(false);
      }
    }

    void loadUpgrades();
    return () => controller.abort();
  }, [membership]);


  useEffect(() => {
    let active = true;

    async function load() {
      const token = getAccessToken();
      const user = getStoredUser();

      if (!token || !user) {
        router.replace("/giris?returnUrl=/panel/uyeligim");
        return;
      }

      if (user.role !== "provider" && user.role !== "admin") {
        router.replace("/hesabim");
        return;
      }

      try {
        const headers = { Authorization: `Bearer ${token}` };

        const [profileResponse, membershipResponse] = await Promise.all([
          fetch(`${apiBaseUrl}/api/provider-panel/me`, {
            headers,
            cache: "no-store",
          }),
          fetch(`${apiBaseUrl}/api/membership-selection/summary?includeExpired=true`, {
            headers,
            cache: "no-store",
          }),
        ]);

        if (!active) return;

        if (profileResponse.status === 401 || membershipResponse.status === 401) {
          clearAuth();
          router.replace("/giris?returnUrl=/panel/uyeligim");
          return;
        }

        if (!profileResponse.ok) {
          setError("İşletme bilgileri yüklenemedi.");
          return;
        }

        setProfile((await profileResponse.json()) as ProviderProfile);

        if (membershipResponse.ok) {
          const data = (await membershipResponse.json()) as MembershipSummary;
          if (active && data?.currentPlan) {
            setRenewalLoading(true);
            setRenewalError("");
            setRenewal(null);
            setUpgradeLoading(true);
            setUpgradeError("");
            setMembership(data);
          }
        } else if (membershipResponse.status !== 404) {
          setError("Üyelik bilgileri alınamadı. Lütfen tekrar deneyin.");
        }
      } catch {
        if (active) setError("Sunucuya bağlanılamadı.");
      } finally {
        if (active) setLoading(false);
      }
    }

    void load();
    return () => {
      active = false;
    };
  }, [router]);

  const days = membership ? remainingDays(membership.expiresAtUtc) : null;
  const activeMembership = days !== null && days > 0;

  const displayExpiresAt =
    renewal?.hasScheduledRenewal && renewal.scheduledExpiresAtUtc
      ? renewal.scheduledExpiresAtUtc
      : membership?.expiresAtUtc;

  const displayDays = displayExpiresAt
    ? remainingDays(displayExpiresAt)
    : null;


  return (
    <SiteLayout hideFooter>
      <div className="min-h-screen bg-background lg:flex">
        {profile && (
          <BusinessSidebar
            providerSlug={profile.slug}
            businessName={profile.businessName}
          />
        )}

        <main className="min-w-0 flex-1 px-4 py-8 sm:px-6 lg:px-8">
          <div className="mx-auto max-w-6xl space-y-6">
            <header>
              <p className="text-sm font-semibold text-muted-foreground">
                İşletme Yönetimi
              </p>
              <h1 className="mt-2 text-3xl font-bold">Üyeliğim</h1>
              <p className="mt-2 text-sm text-muted-foreground">
                Mevcut paketinizin süresini ve hizmet haklarını buradan takip edebilirsiniz.
              </p>
            </header>

            {loading ? (
              <div className="rounded-2xl border border-border bg-card p-6">
                Üyelik bilgileri yükleniyor...
              </div>
            ) : (
              <>
                {error && (
                  <div role="alert" className="rounded-xl border border-red-200 bg-red-50 p-4 text-sm text-red-700">
                    {error}
                  </div>
                )}

                {membership ? (
                  <>
                    <section className="rounded-2xl border border-border bg-card p-6 shadow-sm sm:p-8">
                      <div className="flex flex-wrap items-start justify-between gap-4">
                        <div>
                          <div className="flex items-center gap-2 text-sm text-muted-foreground">
                            <CreditCard className="size-5" />
                            Mevcut Üyelik Paketim
                          </div>
                          <h2 className="mt-3 text-2xl font-bold">
                            {membership.currentPlan.name}
                          </h2>
                        </div>
                        <span className={`rounded-full px-4 py-2 text-sm font-semibold ${
                          activeMembership
                            ? "bg-green-100 text-green-700"
                            : "bg-red-100 text-red-700"
                        }`}>
                          {activeMembership ? "Aktif Üyelik" : "Süresi Dolmuş"}
                        </span>
                      </div>

                      <div className="mt-7 grid gap-4 sm:grid-cols-2 xl:grid-cols-3">
                        <Info label="Başlangıç Tarihi" value={formatDate(membership.startsAtUtc)} />
                        <Info label="Bitiş Tarihi" value={formatDate(displayExpiresAt ?? membership.expiresAtUtc)} />
                        <Info
                          label="Kalan Süre"
                          value={displayDays === null ? "—" : displayDays === 0 ? "Süre doldu" : `${displayDays} gün`}
                        />
                      </div>
                    </section>

                    {!activeMembership && (
                      <div role="alert" className="rounded-xl border border-red-200 bg-red-50 p-5 text-red-700">
                        <h3 className="font-bold">Üyelik Süreniz Sona Ermiştir</h3>
                        <p className="mt-2 text-sm">
                          Üyeliğinizi yenileyene kadar işletmeniz yayında olmayacak ve yeni ihtiyaç talepleri alamayacaktır. Mevcut işletme bilgileriniz korunmaktadır.
                        </p>
                      </div>
                    )}

                    <section className="rounded-2xl border border-border bg-card p-6 shadow-sm sm:p-8">
                      <h2 className="text-xl font-bold">Paket Haklarım</h2>
                      {!activeMembership && (
                        <p className="mt-2 text-sm font-semibold text-red-600">
                          Paket haklarınız askıdadır.
                        </p>
                      )}
                      <div className="mt-5 flex flex-wrap items-center justify-between gap-3 rounded-xl bg-muted/30 p-5">
                        <div>
                          <p className="text-sm text-muted-foreground">
                            Paket hizmet hakkı
                          </p>
                          <p className="mt-1 text-2xl font-bold">
                            {membership.currentPlan.serviceLimit}
                          </p>
                        </div>
                        <CalendarDays className="size-7 text-muted-foreground" />
                      </div>
                      <p className="mt-4 text-sm text-muted-foreground">
                        Üyelik süresi sonunda otomatik yenileme yapılmaz.
                      </p>
                    </section>
                  </>
                ) : !error ? (
                  <section className="rounded-2xl border border-border bg-card p-6 shadow-sm sm:p-8">
                    <h2 className="text-xl font-bold">Aktif Paket Bulunamadı</h2>
                    <p className="mt-2 text-sm text-muted-foreground">
                      Hesabınızda görüntülenebilen bir üyelik paketi bulunmuyor.
                    </p>
                    <Link href="/uyelik" className="mt-5 inline-block rounded-xl border border-border px-5 py-3 text-sm font-semibold">
                      Üyelik Paketlerini İncele
                    </Link>
                  </section>
                ) : null}

                {membership && (
                  <section className="rounded-2xl border border-border bg-card p-6 shadow-sm sm:p-8">
                    <div className="flex items-center gap-3">
                      <CalendarDays className="size-6 text-primary" />
                      <h2 className="text-xl font-bold">Üyelik Yenileme</h2>
                    </div>

                    {renewalLoading ? (
                      <p className="mt-4 text-sm">Yenileme bilgileri hesaplanıyor...</p>
                    ) : renewalError ? (
                      <p role="alert" className="mt-4 text-sm text-red-600">
                        {renewalError}
                      </p>
                    ) : renewal?.hasScheduledRenewal ? (
                      <div className="mt-4 rounded-xl bg-green-50 p-5 text-green-800">
                        <p className="font-bold">Üyeliğiniz yenilenmiştir.</p>
                        <p className="mt-2 text-sm">
                          Yeni döneminiz mevcut üyeliğiniz sona erdiğinde başlayacaktır.
                        </p>
                        {renewal.scheduledExpiresAtUtc && (
                          <p className="mt-2 text-sm font-semibold">
                            Yeni bitiş tarihi: {formatDate(renewal.scheduledExpiresAtUtc)}
                          </p>
                        )}
                      </div>
                    ) : renewal?.hasPendingOrder ? (
                      <div className="mt-4 rounded-xl bg-amber-50 p-5 text-amber-800">
                        <p className="font-semibold">Bekleyen bir ödeme siparişiniz bulunmaktadır.</p>
                        <Link href="/uyelik/odeme?mode=renewal"
                          className="mt-3 inline-block font-bold underline">
                          Mevcut Ödeme Siparişimi Gör
                        </Link>
                      </div>
                    ) : renewal?.canRenew ? (
                      <>
                        <p className="mt-3 text-sm text-muted-foreground">
                          Mevcut işletme bilgilerinizi koruyarak üyeliğinizi bir yıl daha yenileyebilirsiniz.
                        </p>

                        <div className="mt-5 grid gap-4 sm:grid-cols-2">
                          <Info label="Yeni Dönem Başlangıcı"
                            value={renewal.renewal.isEarlyRenewal
                              ? formatDate(renewal.renewal.startsAtUtc)
                              : "Ödeme onay tarihi"} />
                          <Info label="Yeni Dönem Bitişi"
                            value={renewal.renewal.isEarlyRenewal
                              ? formatDate(renewal.renewal.expiresAtUtc)
                              : "Ödeme onayından 1 yıl sonra"} />
                        </div>

                        <div className="mt-5 flex flex-wrap items-center justify-between gap-4 rounded-xl border border-border p-5">
                          <div>
                            <p className="text-sm text-muted-foreground">
                              Yıllık Yenileme Ücreti (KDV dahil)
                            </p>
                            {renewal.renewal.annualPrice > renewal.renewal.effectiveAnnualPrice && (
                              <p className="mt-2 text-sm text-muted-foreground line-through">
                                {formatPrice(renewal.renewal.annualPrice)}
                              </p>
                            )}
                            <p className="mt-1 text-2xl font-bold text-primary">
                              {formatPrice(renewal.renewal.effectiveAnnualPrice)}
                            </p>
                            {renewal.renewal.campaignName && renewal.renewal.campaignDiscountPercent > 0 && (
                              <p className="mt-2 text-sm font-semibold text-green-700">
                                {renewal.renewal.campaignName} (%{renewal.renewal.campaignDiscountPercent})
                              </p>
                            )}
                          </div>

                          <Link href="/uyelik/odeme?mode=renewal"
                            className="rounded-xl bg-primary px-5 py-3 font-semibold text-primary-foreground transition hover:opacity-90">
                            Üyeliğimi Yenile
                          </Link>
                        </div>
                      </>
                    ) : (
                      <p className="mt-4 text-sm text-muted-foreground">
                        Üyelik yenileme şu anda kullanılamıyor.
                      </p>
                    )}
                  </section>
                )}



                {membership && activeMembership && (
                  <section className="rounded-2xl border border-border bg-card p-6 shadow-sm sm:p-8">
                    <div className="flex items-center gap-3">
                      <MessageSquareText className="size-6 text-primary" />
                      <h2 className="text-xl font-bold">Paket Değişikliği</h2>
                    </div>

                    <p className="mt-3 text-sm text-muted-foreground">
                      İşletmenizin ihtiyaçlarına uygun üst pakete geçebilirsiniz.
                      Yeni paketiniz ödeme onayından sonra etkinleşir.
                    </p>

                    {upgradeLoading ? (
                      <p className="mt-5 text-sm">Paketler hesaplanıyor...</p>
                    ) : upgradeError ? (
                      <p role="alert" className="mt-5 text-sm text-red-600">
                        {upgradeError}
                      </p>
                    ) : upgrades?.hasPendingOrder ? (
                      <p className="mt-5 rounded-xl bg-amber-50 p-4 text-sm text-amber-800">
                        Bekleyen bir ödeme siparişiniz bulunmaktadır.
                      </p>
                    ) : upgrades?.options.length ? (
                      <div className="mt-6 grid gap-4 sm:grid-cols-2">
                        {upgrades.options.map((option) => (
                          <div key={option.id} className="rounded-xl border border-border p-5">
                            <h3 className="text-xl font-bold">{option.name}</h3>
                            <p className="mt-2 text-sm text-muted-foreground">
                              {option.serviceLimit} hizmet hakkı
                            </p>
                            <p className="mt-4 text-sm text-muted-foreground">
                              Ödenecek Tutar
                            </p>
                            <p className="mt-1 text-2xl font-bold text-primary">
                              {formatPrice(option.payableAmount)}
                            </p>
                            {option.hasFuturePeriod && (
                              <div className="mt-3 space-y-2 rounded-lg bg-muted/50 p-3 text-sm">
                                <div className="flex justify-between gap-2">
                                  <span>Mevcut dönem farkı</span>
                                  <strong>{formatPrice(option.currentPayableAmount ?? 0)}</strong>
                                </div>
                                <div className="flex justify-between gap-2">
                                  <span>Sonraki dönem farkı</span>
                                  <strong>{formatPrice(option.futurePayableAmount ?? 0)}</strong>
                                </div>
                                <p className="text-xs text-muted-foreground">
                                  Her iki üyelik döneminiz de yeni pakete yükseltilecektir.
                                </p>
                              </div>
                            )}
                            <p className="mt-3 text-sm text-muted-foreground">
                              {option.startsNewPeriod
                                ? "Ödeme onayından itibaren yeni bir yıllık üyelik."
                                : `Mevcut üyelik bitiş tarihi korunur. Kalan süre: ${option.remainingDays} gün.`}
                            </p>
                            {upgrades.canUpgrade && (
                              <Link
                                href={`/uyelik/odeme?mode=upgrade&planId=${encodeURIComponent(option.id)}`}
                                className="mt-5 flex w-full items-center justify-center rounded-xl bg-primary px-4 py-3 font-semibold text-primary-foreground transition hover:opacity-90"
                              >
                                Paketi Yükselt
                              </Link>
                            )}
                          </div>
                        ))}
                      </div>
                    ) : (
                      <p className="mt-5 text-sm text-muted-foreground">
                        {upgrades?.message || "Yükseltilebilecek üst paket bulunmuyor."}
                      </p>
                    )}
                  </section>
                )}
              </>
            )}
          </div>
        </main>
      </div>
    </SiteLayout>
  );
}

function Info({ label, value }: { label: string; value: string }) {
  return (
    <div className="rounded-xl border border-border bg-muted/20 p-5">
      <div className="flex items-center gap-2 text-sm text-muted-foreground">
        <Clock3 className="size-4" />
        {label}
      </div>
      <p className="mt-3 text-lg font-semibold">{value}</p>
    </div>
  );
}
