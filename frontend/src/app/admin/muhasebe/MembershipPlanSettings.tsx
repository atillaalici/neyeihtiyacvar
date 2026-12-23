"use client";

import { useEffect, useState } from "react";
import { Button } from "@/components/ui/button";
import { adminFetch } from "@/lib/admin-api";
import { apiBaseUrl } from "@/lib/api";

const features = [
  ["mapVisibility", "Haritada görünürlük"],
  ["photoEnabled", "Fotoğraf galerisi"],
  ["videoEnabled", "Video"],
  ["featuredBadgeEnabled", "Öne çıkan işletme rozeti"],
  ["searchPriorityEnabled", "Arama önceliği"],
  ["advancedStatisticsEnabled", "Gelişmiş istatistikler"],
  ["catalogCampaignEnabled", "Katalog ve kampanya"],
  ["prioritySupportEnabled", "Öncelikli destek"],
] as const;

type FeatureKey = typeof features[number][0];

type Plan = Record<FeatureKey, boolean> & {
  id: string;
  code: string;
  name: string;
  description: string;
  annualPrice: number;
  serviceLimit: number;
  workLimit: number | null;
  isRecommended: boolean;
  isActive: boolean;
  campaignEnabled: boolean;
  campaignName: string | null;
  campaignDiscountPercent: number;
  campaignStartsAtUtc: string | null;
  campaignEndsAtUtc: string | null;
  updatedAtUtc: string;
  pricing: {
    isCampaignActive: boolean;
    effectiveAnnualPrice: number;
  };
};

const inputClass =
  "h-10 w-full rounded-xl border border-input bg-background px-3 text-sm";

const money = (value: number) =>
  value.toLocaleString("tr-TR", {
    style: "currency",
    currency: "TRY",
  });

function localDate(value: string | null) {
  if (!value) return "";
  const date = new Date(value);
  if (!Number.isFinite(date.getTime())) return "";
  return new Date(
    date.getTime() - date.getTimezoneOffset() * 60000
  ).toISOString().slice(0, 16);
}

async function request(path = "", init?: RequestInit) {
  const response = await adminFetch(
    `${apiBaseUrl}/api/admin/accounting/membership-plans${path}`,
    { cache: "no-store", ...init }
  );

  const data = await response.json().catch(() => null);

  if (!response.ok) {
    throw new Error(data?.message || "Paket işlemi başarısız.");
  }

  return data;
}

export default function MembershipPlanSettings() {
  const [plans, setPlans] = useState<Plan[]>([]);
  const [loading, setLoading] = useState(true);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [message, setMessage] = useState("");

  useEffect(() => {
    let active = true;
    const controller = new AbortController();

    request("", { signal: controller.signal })
      .then(data => {
        if (!active) return;

        if (!Array.isArray(data?.plans)) {
          throw new Error("Paket bilgileri alınamadı.");
        }

        setPlans(data.plans);
      })
      .catch(err => {
        if (!active) return;
        setError(err instanceof Error ? err.message : "Paketler yüklenemedi.");
      })
      .finally(() => {
        if (active) setLoading(false);
      });

    return () => {
      active = false;
      controller.abort();
    };
  }, []);

  function update<K extends keyof Plan>(
    id: string,
    key: K,
    value: Plan[K]
  ) {
    setPlans(old => old.map(plan =>
      plan.id === id ? { ...plan, [key]: value } : plan
    ));
    setMessage("");
  }

  async function save(plan: Plan) {
    setError("");
    setMessage("");

    if (
      !plan.name.trim() ||
      !Number.isFinite(plan.annualPrice) ||
      plan.annualPrice <= 0 ||
      !Number.isInteger(plan.serviceLimit) ||
      plan.serviceLimit <= 0 ||
      (plan.workLimit !== null &&
        (!Number.isInteger(plan.workLimit) ||
          plan.workLimit <= 0 ||
          plan.workLimit > 2147483647)) ||
      !Number.isFinite(plan.campaignDiscountPercent) ||
      plan.campaignDiscountPercent < 0 ||
      plan.campaignDiscountPercent >= 100
    ) {
      setError("Paket bilgilerini kontrol ediniz.");
      return;
    }

    if (
      plan.campaignStartsAtUtc &&
      plan.campaignEndsAtUtc &&
      new Date(plan.campaignEndsAtUtc) <=
        new Date(plan.campaignStartsAtUtc)
    ) {
      setError("Kampanya bitiş tarihi başlangıçtan sonra olmalıdır.");
      return;
    }

    if (!window.confirm(
      `${plan.name} paketinin ayarları kaydedilsin mi?`
    )) return;

    setBusy(true);

    try {
      await request(`/${plan.id}`, {
        method: "PUT",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          name: plan.name,
          description: plan.description,
          annualPrice: plan.annualPrice,
          serviceLimit: plan.serviceLimit,
          workLimit: plan.workLimit,
          isRecommended: plan.isRecommended,
          isActive: plan.isActive,
          campaignEnabled: plan.campaignEnabled,
          campaignName: plan.campaignName,
          campaignDiscountPercent: plan.campaignDiscountPercent,
          campaignStartsAtUtc: plan.campaignStartsAtUtc,
          campaignEndsAtUtc: plan.campaignEndsAtUtc,
          ...Object.fromEntries(
            features.map(([key]) => [key, plan[key]])
          ),
          expectedUpdatedAtUtc: plan.updatedAtUtc,
        }),
      });

      const data = await request();

      if (!Array.isArray(data?.plans)) {
        throw new Error("Kayıt yapıldı ancak güncel paketler alınamadı. Sayfayı yenileyiniz.");
      }

      const saved = data.plans.find((item: Plan) => item.id === plan.id);

      if (!saved) {
        throw new Error("Güncel paket kaydı bulunamadı. Sayfayı yenileyiniz.");
      }

      setPlans(old => old.map(item =>
        item.id === plan.id ? saved : item
      ));

      setMessage(`${plan.name} paket ayarları kaydedildi.`);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Kayıt başarısız.");
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="mt-5 space-y-5">
      <div>
        <h2 className="text-xl font-bold">
          Paket ve Kampanya Ayarları
        </h2>
        <p className="mt-1 text-sm text-muted-foreground">
          KOBİ üyeliğinin yıllık satış fiyatını, kampanyasını ve haklarını yönetin.
          Fiyata KDV dahildir.
        </p>
      </div>

      {error && (
        <div role="alert" className="rounded-xl border border-red-200 bg-red-50 p-3 text-sm text-red-700">
          {error}
        </div>
      )}

      {message && (
        <div role="status" className="rounded-xl border border-green-200 bg-green-50 p-3 text-sm text-green-700">
          {message}
        </div>
      )}

      {loading ? (
        <p className="text-sm">Paket yükleniyor...</p>
      ) : (
        <div className="mx-auto grid max-w-2xl gap-4">
          {plans.map(plan => {
            const discount = Math.round(
              plan.annualPrice * plan.campaignDiscountPercent
            ) / 100;

            return (
              <form
                key={plan.id}
                className="rounded-2xl border border-border bg-card p-5 shadow-soft"
                onSubmit={event => {
                  event.preventDefault();
                  if (!busy) void save(plan);
                }}
              >
                <fieldset disabled={busy} className="space-y-4">
                  <div className="flex items-center justify-between gap-2">
                    <h3 className="text-lg font-bold">{plan.name}</h3>
                    <span className="text-xs text-muted-foreground">
                      {plan.isActive ? "Aktif" : "Pasif"}
                    </span>
                  </div>

                  <label className="block space-y-1 text-sm">
                    <span>Paket adı</span>
                    <input
                      className={inputClass}
                      required
                      maxLength={100}
                      value={plan.name}
                      onChange={e => update(plan.id, "name", e.target.value)}
                    />
                  </label>

                  <label className="block space-y-1 text-sm">
                    <span>Paket açıklaması</span>
                    <textarea
                      className="min-h-20 w-full rounded-xl border border-input bg-background p-3 text-sm"
                      maxLength={500}
                      value={plan.description}
                      onChange={e => update(plan.id, "description", e.target.value)}
                    />
                  </label>

                  <label className="block space-y-1 text-sm">
                    <span>Yıllık fiyat (TL)</span>
                    <input
                      className={inputClass}
                      type="number"
                      required
                      min="0.01"
                      max="9999999999.99"
                      step="0.01"
                      value={plan.annualPrice}
                      onChange={e => update(plan.id, "annualPrice", Number(e.target.value))}
                    />
                  </label>

                  <label className="block space-y-1 text-sm">
                    <span>Hizmet seçim hakkı</span>
                    <input
                      className={inputClass}
                      type="number"
                      required
                      min="1"
                      step="1"
                      value={plan.serviceLimit}
                      onChange={e => update(plan.id, "serviceLimit", Number(e.target.value))}
                    />
                  </label>

                  <label className="block space-y-1 text-sm">
                    <span>Hizmet başına C kategorisi seçim hakkı</span>
                    <input
                      className={inputClass}
                      type="number"
                      required={plan.workLimit !== null}
                      disabled={plan.workLimit === null}
                      min="1"
                      max="2147483647"
                      step="1"
                      placeholder="Sınırsız"
                      value={plan.workLimit ?? ""}
                      onChange={e => update(plan.id, "workLimit", Number(e.target.value))}
                    />
                  </label>

                  <label className="flex items-center gap-2 text-sm">
                    <input
                      type="checkbox"
                      checked={plan.workLimit === null}
                      onChange={e => update(
                        plan.id,
                        "workLimit",
                        e.target.checked ? null : 1
                      )}
                    />
                    Sınırsız C kategorisi
                  </label>

                  <div className="rounded-xl border border-border bg-muted/30 p-3 text-sm">
                    <div className="flex justify-between gap-2">
                      <span>Toplam C kategorisi kapasitesi</span>
                      <strong>
                        {plan.workLimit === null
                          ? "Sınırsız"
                          : plan.serviceLimit * plan.workLimit}
                      </strong>
                    </div>
                  </div>

                  <div className="space-y-3 border-t border-border pt-4">
                    <h4 className="font-bold">Kampanya Ayarları</h4>

                    <label className="flex items-center gap-2 text-sm">
                      <input
                        type="checkbox"
                        checked={plan.campaignEnabled}
                        onChange={e => update(plan.id, "campaignEnabled", e.target.checked)}
                      />
                      Kampanya aktif
                    </label>

                    <p className="text-xs text-muted-foreground">
                      Aktif kampanya, belirlenen tarih aralığında uygulanır.
                    </p>

                    <label className="block space-y-1 text-sm">
                      <span>Kampanya adı</span>
                      <input
                        className={inputClass}
                        maxLength={150}
                        value={plan.campaignName ?? ""}
                        onChange={e => update(plan.id, "campaignName", e.target.value)}
                      />
                    </label>

                    <label className="block space-y-1 text-sm">
                      <span>İndirim oranı (%)</span>
                      <input
                        className={inputClass}
                        type="number"
                        min="0"
                        max="99.99"
                        step="0.01"
                        required
                        value={plan.campaignDiscountPercent}
                        onChange={e => update(plan.id, "campaignDiscountPercent", Number(e.target.value))}
                      />
                    </label>

                    {([
                      ["campaignStartsAtUtc", "Başlangıç tarihi"],
                      ["campaignEndsAtUtc", "Bitiş tarihi"],
                    ] as const).map(([key, label]) => (
                      <label key={key} className="block space-y-1 text-sm">
                        <span>{label}</span>
                        <input
                          className={inputClass}
                          type="datetime-local"
                          value={localDate(plan[key])}
                          onChange={e => update(
                            plan.id,
                            key,
                            e.target.value
                              ? new Date(e.target.value).toISOString()
                              : null
                          )}
                        />
                      </label>
                    ))}

                    <div className="rounded-xl border border-border bg-muted/30 p-3 text-sm">
                      <div className="flex justify-between gap-2">
                        <span>Normal fiyat</span>
                        <strong>{money(plan.annualPrice)}</strong>
                      </div>
                      <div className="mt-2 flex justify-between gap-2">
                        <span>Kampanya indirimi</span>
                        <strong>{money(discount)}</strong>
                      </div>
                      <div className="mt-2 flex justify-between gap-2 border-t border-border pt-2">
                        <span>İndirimli fiyat (önizleme)</span>
                        <strong className="text-primary">
                          {money(plan.annualPrice - discount)}
                        </strong>
                      </div>
                    </div>
                  </div>

                  <div className="space-y-3 border-t border-border pt-4">
                    <h4 className="font-bold">Paket Özellikleri</h4>

                    {features.map(([key, label]) => (
                      <label key={key} className="flex items-center gap-2 text-sm">
                        <input
                          type="checkbox"
                          checked={plan[key]}
                          onChange={e => update(plan.id, key, e.target.checked)}
                        />
                        {label}
                      </label>
                    ))}
                  </div>

                  <div className="space-y-3 border-t border-border pt-4">
                    <label className="flex items-center gap-2 text-sm">
                      <input
                        type="checkbox"
                        checked={plan.isActive}
                        disabled={plan.isActive}
                        onChange={e => update(plan.id, "isActive", e.target.checked)}
                      />
                      Paket satışa açık
                    </label>

                    <label className="flex items-center gap-2 text-sm">
                      <input
                        type="checkbox"
                        checked={plan.isRecommended}
                        onChange={e => update(plan.id, "isRecommended", e.target.checked)}
                      />
                      Önerilen paket
                    </label>
                  </div>

                  <Button type="submit" disabled={busy} className="w-full">
                    {busy ? "Kaydediliyor..." : "Paket Ayarlarını Kaydet"}
                  </Button>
                </fieldset>
              </form>
            );
          })}
        </div>
      )}
    </div>
  );
}
