"use client";

import { useCallback, useEffect, useState } from "react";
import { useRouter } from "next/navigation";
import { FileSpreadsheet } from "lucide-react";
import { Button } from "@/components/ui/button";
import { adminFetch } from "@/lib/admin-api";
import { apiBaseUrl } from "@/lib/api";
import MembershipPlanSettings from "./MembershipPlanSettings";

type Tab = "payments" | "pending" | "issued" | "bank" | "settings" | "plans";

type Payment = {
  orderId: string;
  canMarkUnreceived: boolean;
  updatedAtUtc: string;
  canReview: boolean;
  orderType: string;
  finalAmount: number;
  status: string;
  paymentStatus: string;
  paymentReference: string | null;
  createdAtUtc: string;
  paymentReportedAtUtc: string | null;
  bankAccountSnapshotJson: string | null;
};

type Invoice = {
  id: string;
  status: string;
  orderType: string;
  billingSnapshotJson: string;
  serviceSummary: string;
  netAmount: number | null;
  vatRate: number | null;
  vatAmount: number | null;
  totalAmount: number;
  invoiceNumber: string | null;
  invoiceType: string | null;
  invoiceDate: string | null;
  paidAtUtc: string | null;
};

type Bank = {
  bankName: string;
  accountHolder: string;
  iban: string;
};

type InvoiceSettings = {
  vatRate: number | null;
  membershipDescription: string;
};

const emptyInvoiceSettings: InvoiceSettings = {
  vatRate: null,
  membershipDescription: "Yıllık dijital üyelik ve vitrin hizmeti",
};

const emptyBank: Bank = {
  bankName: "",
  accountHolder: "",
  iban: "",
};

const tabs: { id: Tab; label: string }[] = [
  { id: "payments", label: "Ödeme İşlemleri" },
  { id: "pending", label: "Fatura Kesilecekler" },
  { id: "issued", label: "Kesilen Faturalar" },
  { id: "bank", label: "Banka Bilgileri" },
  { id: "settings", label: "Fatura Ayarları" },
  { id: "plans", label: "Üyelik ve Kampanya Ayarları" },
];

const inputClass =
  "h-10 w-full rounded-xl border border-input bg-background px-3 text-sm";

const cardClass =
  "rounded-2xl border border-border bg-card p-5 shadow-soft";

const money = (value: number) =>
  value.toLocaleString("tr-TR", {
    style: "currency",
    currency: "TRY",
  });

const dateText = (value: string | null) =>
  value ? new Date(value).toLocaleDateString("tr-TR") : "—";

const paymentLabels: Record<string, string> = {
  awaiting_transfer: "Havale/EFT bekleniyor",
  reported: "Banka kontrolü bekleniyor",
  paid: "Ödeme onaylandı",
  not_started: "Başlatılmadı",
};

function operationLabel(type: string) {
  if (type === "initial") return "Yeni üyelik";
  if (type === "renewal") return "Üyelik yenileme";
  return "Üyelik işlemi";
}

function canMarkUnreceived(payment: Payment) {
  return payment.canMarkUnreceived === true && payment.orderType === "initial" &&
    payment.status === "pending" && !!payment.updatedAtUtc &&
    (payment.paymentStatus === "reported" || payment.paymentStatus === "awaiting_transfer");
}

function canReview(payment: Payment) {
  return payment.canReview === true &&
    (payment.orderType === "initial" || payment.orderType === "renewal") &&
    payment.status === "pending" && payment.paymentStatus === "reported";
}

function snapshot(raw: string | null): Record<string, string> {
  try {
    const value = JSON.parse(raw || "{}");
    if (!value || typeof value !== "object") return {};
    return Object.fromEntries(
      Object.entries(value).map(([key, val]) => [
        key.toLowerCase(),
        val == null ? "" : String(val),
      ]),
    );
  } catch {
    return {};
  }
}

async function request(path: string, init?: RequestInit) {
  const response = await adminFetch(
    `${apiBaseUrl}/api/admin/accounting${path}`,
    init,
  );

  const data = await response.json().catch(() => null);

  if (!response.ok) {
    throw new Error(data?.message || "İşlem gerçekleştirilemedi.");
  }

  return data;
}

function jsonRequest(method: string, body: object): RequestInit {
  return {
    method,
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(body),
  };
}

export default function AdminAccountingPage() {
  const router = useRouter();
  const [tab, setTab] = useState<Tab>("payments");
  const [payments, setPayments] = useState<Payment[]>([]);
  const [invoices, setInvoices] = useState<Invoice[]>([]);
  const [bank, setBank] = useState<Bank>(emptyBank);
  const [invoiceSettings, setInvoiceSettings] =
    useState<InvoiceSettings>(emptyInvoiceSettings);
  const [settingsLoaded, setSettingsLoaded] = useState(false);
  const [loading, setLoading] = useState(true);
  const [busy, setBusy] = useState(false);
  const [exporting, setExporting] = useState(false);
  const [error, setError] = useState("");
  const [message, setMessage] = useState("");

  const [selectedPayment, setSelectedPayment] =
    useState<Payment | null>(null);
  const [receivedAmount, setReceivedAmount] = useState("");
  const [reference, setReference] = useState("");
  const [note, setNote] = useState("");

  const [selectedInvoice, setSelectedInvoice] =
    useState<Invoice | null>(null);
  const [invoiceNumber, setInvoiceNumber] = useState("");
  const [invoiceType, setInvoiceType] = useState("e-arsiv");
  const [invoiceDate, setInvoiceDate] = useState("");

  const loadAll = useCallback(async () => {
    setLoading(true);
    setSettingsLoaded(false);
    setError("");

    try {
      const [p, i, b, f] = await Promise.all([
        request("/payments"),
        request("/invoices"),
        request("/bank-account"),
        request("/invoice-settings"),
      ]);

      setPayments(p.payments);
      setInvoices(i.invoices);
      setBank(b.account || emptyBank);
      setInvoiceSettings(f.settings || emptyInvoiceSettings);
      setSettingsLoaded(true);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Kayıtlar alınamadı.");
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    let active = true;
    const controller = new AbortController();
    const options = { signal: controller.signal };

    Promise.all([
      request("/payments", options),
      request("/invoices", options),
      request("/bank-account", options),
      request("/invoice-settings", options),
    ])
      .then(([p, i, b, f]) => {
        if (!active) return;

        setPayments(p.payments);
        setInvoices(i.invoices);
        setBank(b.account || emptyBank);
        setInvoiceSettings(f.settings || emptyInvoiceSettings);
        setSettingsLoaded(true);
      })
      .catch(err => {
        if (!active) return;
        setError(err instanceof Error ? err.message : "Kayıtlar alınamadı.");
      })
      .finally(() => {
        if (active) setLoading(false);
      });

    return () => {
      active = false;
      controller.abort();
    };
  }, []);

  useEffect(() => {
    if (tab !== "payments" || loading || busy || selectedPayment) return;

    let active = true;
    let refreshing = false;
    const controller = new AbortController();

    async function refreshPayments() {
      if (!active || refreshing || document.hidden) return;

      refreshing = true;

      try {
        const data = await request("/payments", {
          signal: controller.signal,
          cache: "no-store",
        });

        if (active && Array.isArray(data?.payments)) {
          setPayments(data.payments);
        }
      } catch {
        // Gecici baglanti hatasinda mevcut listeyi koru.
      } finally {
        refreshing = false;
      }
    }

    const timer = window.setInterval(() => {
      void refreshPayments();
    }, 30_000);

    return () => {
      active = false;
      window.clearInterval(timer);
      controller.abort();
    };
  }, [tab, loading, busy, selectedPayment]);

  async function runAction(action: () => Promise<void>, success: string) {
    setBusy(true);
    setError("");
    setMessage("");

    try {
      await action();
      setMessage(success);
      await loadAll();
    } catch (err) {
      setError(err instanceof Error ? err.message : "İşlem başarısız.");
    } finally {
      setBusy(false);
    }
  }

  async function exportInvoices(status: "pending" | "issued") {
    setExporting(true);
    setError("");
    setMessage("");

    try {
      const response = await adminFetch(
        `${apiBaseUrl}/api/admin/accounting/invoices/export?status=${status}`,
        { cache: "no-store" },
      );

      if (!response.ok) {
        const data = await response.json().catch(() => null);
        throw new Error(data?.message || "Excel dosyası oluşturulamadı.");
      }

      const contentType = response.headers.get("content-type") || "";

      if (!contentType.includes("spreadsheetml.sheet")) {
        throw new Error("Geçersiz Excel dosyası.");
      }

      const blob = await response.blob();
      const url = URL.createObjectURL(blob);
      const link = document.createElement("a");

      const prefix = status === "pending"
        ? "fatura-kesilecekler"
        : "kesilen-faturalar";

      const today = new Date().toLocaleDateString("sv-SE", {
        timeZone: "Europe/Istanbul",
      });

      link.href = url;
      link.download = `${prefix}-${today}.xlsx`;

      document.body.appendChild(link);
      link.click();
      link.remove();

      window.setTimeout(() => URL.revokeObjectURL(url), 1000);

      setMessage("Excel dosyası indirmeye hazırlandı.");
    } catch (err) {
      setError(err instanceof Error ? err.message : "Excel aktarımı başarısız.");
    } finally {
      setExporting(false);
    }
  }

  const pending = invoices.filter((i) => i.status === "pending");
  const issued = invoices.filter((i) => i.status === "issued");
  const reported = payments.filter(
    (p) => p.status === "pending" && p.paymentStatus === "reported",
  );

  return (
    <>

      <section className="section-shell py-8 sm:py-10">
        {error && (
          <div role="alert" className="mb-4 rounded-xl border border-red-200 bg-red-50 p-3 text-sm text-red-700">
            {error}
          </div>
        )}

        {message && (
          <div role="status" className="mb-4 rounded-xl border border-green-200 bg-green-50 p-3 text-sm text-green-700">
            {message}
          </div>
        )}

        <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
          {[
            ["Ödeme Onayı Bekleyen", reported.length],
            ["Fatura Kesilecekler", pending.length],
            ["Kesilen Faturalar", issued.length],
            ["Onaylanan Tahsilat", money(
              payments.filter(p => p.paymentStatus === "paid")
                .reduce((sum, p) => sum + p.finalAmount, 0)
            )],
          ].map(([label, value]) => (
            <div key={label} className={cardClass}>
              <p className="text-xs text-muted-foreground">{label}</p>
              <p className="mt-1 text-2xl font-black">{value}</p>
            </div>
          ))}
        </div>

        <div className="mt-5 flex flex-wrap gap-2">
          {tabs.map((item) => (
            <Button
              key={item.id}
              type="button"
              disabled={busy}
              variant={tab === item.id ? "default" : "outline"}
              onClick={() => {
                setTab(item.id);
                setSelectedPayment(null);
                setSelectedInvoice(null);
              }}
            >
              {item.label}
            </Button>
          ))}
          <Button
            variant="outline"
            disabled={loading || busy}
            onClick={() => void loadAll()}
          >
            Yenile
          </Button>
        </div>

        {loading ? (
          <p className="mt-6 text-sm text-muted-foreground">
            Kayıtlar yükleniyor...
          </p>
        ) : tab === "payments" ? (
          <div className="mt-5 space-y-3">
            {payments.length === 0 && (
              <div className={cardClass}>Henüz ödeme kaydı bulunmuyor.</div>
            )}

            {payments.map((payment) => {
              const info = snapshot(payment.bankAccountSnapshotJson);

              return (
                <div key={payment.orderId} className={cardClass}>
                  <div className="flex flex-wrap items-start justify-between gap-3">
                    <div>
                      <h2 className="font-bold">
                        {info.description || "İşletme"}
                      </h2>
                      <p className="mt-1 text-xs font-semibold text-primary">
                        {operationLabel(payment.orderType)}
                      </p>
                      <p className="mt-2 text-sm">
                        {payment.status === "expired"
                          ? "Süresi doldu"
                          : paymentLabels[payment.paymentStatus] || payment.paymentStatus}
                      </p>
                      <p className="text-xs text-muted-foreground">
                        Sipariş: {dateText(payment.createdAtUtc)}
                        {" · "}Bildirim: {dateText(payment.paymentReportedAtUtc)}
                      </p>
                      {payment.paymentReference && (
                        <p className="text-xs">
                          Referans: {payment.paymentReference}
                        </p>
                      )}
                    </div>
                    <p className="text-xl font-bold">
                      {money(payment.finalAmount)}
                    </p>
                  </div>

                  {payment.status === "pending" && payment.paymentStatus === "reported" &&
                    !canReview(payment) && (
                      <p className="mt-3 text-sm text-amber-700">
                        Bu ödeme panelden onaylanamıyor. Sipariş bilgilerini kontrol edin.
                      </p>
                    )}

                  {canReview(payment) && (
                    <Button
                      className="mt-4"
                      disabled={busy}
                      onClick={() => {
                        setSelectedPayment(payment);
                        setReceivedAmount("");
                        setReference("");
                        setNote("");
                      }}
                    >
                      Ödemeyi İncele
                    </Button>
                  )}

                  {canMarkUnreceived(payment) && !selectedPayment && (
                    <button
                      type="button"
                      className={`mt-4 rounded-xl border border-red-300 px-4 py-2 text-sm font-semibold text-red-700 hover:bg-red-50 disabled:opacity-50${canReview(payment) ? " sm:ml-3" : ""}`}
                      disabled={busy}
                      onClick={() => {
                        const warning = payment.paymentStatus === "reported"
                          ? "Kullanıcı ödeme bildirimi yaptı.\n"
                          : "";
                        if (!window.confirm(
                          warning +
                          (info.description || "İşletme") + " · " + money(payment.finalAmount) +
                          "\nSipariş " + payment.orderId.slice(0, 8) +
                          "\n\nBanka hareketlerini kontrol ettiniz ve ödemenin gelmediğini doğruladınız mı?" +
                          "\n\nSipariş kapanacak. Kullanıcıya işletme kaydının tamamlanamadığını ve hesabının açık kaldığını bildiren bir e-posta gönderilecek."
                        )) return;
                        void runAction(async () => {
                          const result = await request(
                            `/payments/${payment.orderId}/not-received`,
                            jsonRequest("POST", {
                              bankChecked: true,
                              expectedPaymentStatus: payment.paymentStatus,
                              expectedUpdatedAtUtc: payment.updatedAtUtc,
                            }),
                          );
                          if (!result?.closed || !result?.emailQueued) {
                            throw new Error("İşlem doğrulanamadı. Sipariş listesini yenileyin.");
                          }
                        }, "Sipariş kapatıldı. Kullanıcıya gönderilecek e-posta kuyruğa alındı.");
                      }}
                    >
                      Ödeme Gelmedi
                    </button>
                  )}

                  {canReview(payment) && selectedPayment?.orderId === payment.orderId && (
                    <form
                      className="mt-4 grid gap-3 border-t border-border pt-4"
                      onSubmit={(event) => {
                        event.preventDefault();

                        if (Number(receivedAmount) !== payment.finalAmount) {
                          setError("Banka tutarı sipariş tutarıyla eşleşmiyor.");
                          return;
                        }

                        if (!window.confirm(
                          payment.orderType === "renewal"
                              ? "Banka hareketini kontrol ettiniz mi? Üyelik yenileme ödemesi onaylansın mı?"
                              : "Banka hareketini kontrol ettiniz mi? Ödeme onaylansın mı?"
                        )) return;

                        void runAction(async () => {
                          const result = await request(
                            `/payments/${payment.orderId}/approve`,
                            jsonRequest("POST", {
                              receivedAmount: Number(receivedAmount),
                              paymentReference: reference,
                              note,
                            }),
                          );
                          setSelectedPayment(null);

                          if (result?.applicationId) {
                            router.push(
                              `/admin/basvurular/${encodeURIComponent(result.applicationId)}`
                            );
                          }
                        }, payment.orderType === "renewal"
                            ? "Ödeme onaylandı. Üyelik yenileme işlemi tamamlandı."
                            : "Ödeme onaylandı.");
                      }}
                    >
                      <label className="text-sm">
                        Bankaya gelen gerçek tutar
                        <input
                          className={inputClass}
                          type="number"
                          min="0.01"
                          step="0.01"
                          required
                          value={receivedAmount}
                          onChange={e => setReceivedAmount(e.target.value)}
                        />
                      </label>

                      <label className="text-sm">
                        Banka işlem referansı
                        <input
                          className={inputClass}
                          required
                          maxLength={200}
                          value={reference}
                          onChange={e => setReference(e.target.value)}
                        />
                      </label>

                      <label className="text-sm">
                        Yönetici notu (isteğe bağlı)
                        <input
                          className={inputClass}
                          maxLength={500}
                          value={note}
                          onChange={e => setNote(e.target.value)}
                        />
                      </label>

                      <div className="flex flex-wrap gap-2">
                        <Button type="submit" disabled={busy}>
                          Ödemeyi Onayla
                        </Button>
                        <Button
                          type="button"
                          variant="outline"
                          disabled={busy}
                          onClick={() => setSelectedPayment(null)}
                        >
                          Vazgeç
                        </Button>
                      </div>
                    </form>
                  )}
                </div>
              );
            })}
          </div>
        ) : tab === "plans" ? (
          <MembershipPlanSettings />
        ) : tab === "settings" ? (
          <form
            className={cardClass + " mt-5 max-w-2xl space-y-5"}
            onSubmit={(event) => {
              event.preventDefault();

              if (!settingsLoaded || busy || loading) return;

              const rate = invoiceSettings.vatRate;

              if (rate !== null &&
                  (!Number.isFinite(rate) || rate < 0 || rate > 100)) {
                setError("KDV oranı 0 ile 100 arasında olmalıdır.");
                return;
              }

              if (!window.confirm(
                "Yeni faturalar için fatura ayarları güncellensin mi? Mevcut faturalar değiştirilmeyecektir."
              )) return;

              void runAction(async () => {
                await request(
                  "/invoice-settings",
                  jsonRequest("PUT", invoiceSettings),
                );
              }, "Fatura ayarları kaydedildi.");
            }}
          >
            <div>
              <h2 className="font-display text-lg font-bold">
                Fatura Ayarları
              </h2>
              <p className="mt-1 text-sm text-muted-foreground">
                Üyelik faturalarında kullanılacak
                merkezi fatura bilgileri.
              </p>
            </div>

            <label className="block space-y-2 text-sm">
              <span className="font-medium">KDV Oranı (%)</span>
              <input
                className={inputClass}
                type="number"
                min="0"
                max="100"
                step="0.01"
                placeholder="Henüz belirlenmedi"
                disabled={busy || loading || !settingsLoaded}
                value={invoiceSettings.vatRate ?? ""}
                onChange={e => setInvoiceSettings(old => ({
                  ...old,
                  vatRate: e.target.value === ""
                    ? null
                    : Number(e.target.value),
                }))}
              />
              <span className="block text-xs text-muted-foreground">
                Boş bırakılırsa KDV hesaplaması yapılmaz.
                Sıfır girilirse KDV oranı %0 olarak kaydedilir.
              </span>
            </label>

            <div className="space-y-2 text-sm">
              <p className="font-medium">Fiyatlandırma Şekli</p>
              <div className="rounded-xl border border-border bg-muted/30 p-3 font-semibold">
                KDV Dahil
              </div>
              <p className="text-xs text-muted-foreground">
                KDV oranı değişse bile üyelik fiyatı değişmez.
              </p>
            </div>

            <label className="block space-y-2 text-sm">
              <span className="font-medium">
                Üyelik Hizmet Açıklaması
              </span>
              <input
                className={inputClass}
                required
                maxLength={250}
                disabled={busy || loading || !settingsLoaded}
                value={invoiceSettings.membershipDescription}
                onChange={e => setInvoiceSettings(old => ({
                  ...old,
                  membershipDescription: e.target.value,
                }))}
              />
            </label>


            <div className="rounded-xl border border-border bg-muted/30 p-4 text-sm">
              <p className="font-semibold">Mevcut Faturaların Korunması</p>
              <p className="mt-1 text-muted-foreground">
                KDV oranı değişiklikleri mevcut faturaların
                kayıtlı tutarlarını değiştirmez.
              </p>
            </div>

            <Button
              type="submit"
              disabled={busy || loading || !settingsLoaded}
            >
              {busy ? "Kaydediliyor..." : "Fatura Ayarlarını Kaydet"}
            </Button>
          </form>
        ) : tab === "bank" ? (
          <form
            className={cardClass + " mt-5 max-w-2xl space-y-4"}
            onSubmit={(event) => {
              event.preventDefault();

              if (!window.confirm(
                "Yeni siparişlerde kullanılacak banka bilgileri güncellensin mi?"
              )) return;

              void runAction(async () => {
                await request("/bank-account", jsonRequest("PUT", bank));
              }, "Banka bilgileri kaydedildi.");
            }}
          >
            <h2 className="font-display text-lg font-bold">
              Havale / EFT Hesabı
            </h2>

            {([
              ["bankName", "Banka adı", 150],
              ["accountHolder", "Hesap sahibi", 250],
              ["iban", "IBAN", 34],
            ] as const).map(([key, label, max]) => (
              <label key={key} className="block text-sm">
                {label}
                <input
                  className={inputClass}
                  required
                  maxLength={max}
                  value={bank[key]}
                  onChange={e => setBank(old => ({
                    ...old,
                    [key]: e.target.value,
                  }))}
                />
              </label>
            ))}

            <Button type="submit" disabled={busy}>
              Banka Bilgilerini Kaydet
            </Button>
          </form>
        ) : (
          <div className="mt-5 space-y-3">
            <div className="flex flex-wrap items-center justify-between gap-3">
              <h2 className="text-lg font-bold">
                {tab === "pending"
                  ? "Fatura Kesilecekler"
                  : "Kesilen Faturalar"}
              </h2>

              <Button
                type="button"
                disabled={
                  loading || busy || exporting ||
                  (tab === "pending" ? pending : issued).length === 0
                }
                onClick={() => void exportInvoices(
                  tab === "pending" ? "pending" : "issued"
                )}
                className="gap-2 bg-emerald-700 text-white hover:bg-emerald-800"
              >
                <FileSpreadsheet className="size-4" />
                {exporting ? "Hazırlanıyor..." : "Excel'e Aktar"}
              </Button>
            </div>

            {(tab === "pending" ? pending : issued).length === 0 && (
              <div className={cardClass}>Bu bölümde fatura kaydı bulunmuyor.</div>
            )}

            {(tab === "pending" ? pending : issued).map((invoice) => {
              const billing = snapshot(invoice.billingSnapshotJson);

              return (
                <div key={invoice.id} className={cardClass}>
                  <div className="flex flex-wrap justify-between gap-3">
                    <div>
                      <h2 className="font-bold">
                        {billing.nameortitle || billing.fullname || "Fatura kaydı"}
                      </h2>
                      <p className="text-sm text-muted-foreground">
                        {operationLabel(invoice.orderType)}
                      </p>
                    </div>
                    <p className="text-xl font-bold">
                      {money(invoice.totalAmount)}
                    </p>
                  </div>

                  {invoice.serviceSummary && (
                    <p className="mt-3 text-sm">
                      {invoice.serviceSummary}
                    </p>
                  )}

                  <div className="mt-3 grid gap-2 text-sm sm:grid-cols-3">
                    <div>
                      <p className="text-xs text-muted-foreground">KDV hariç tutar</p>
                      <p className="font-medium">
                        {invoice.netAmount != null
                          ? money(invoice.netAmount) : "—"}
                      </p>
                    </div>
                    <div>
                      <p className="text-xs text-muted-foreground">KDV oranı</p>
                      <p className="font-medium">
                        {invoice.vatRate != null
                          ? `%${invoice.vatRate.toLocaleString("tr-TR")}`
                          : "Belirlenmemiş"}
                      </p>
                    </div>
                    <div>
                      <p className="text-xs text-muted-foreground">KDV tutarı</p>
                      <p className="font-medium">
                        {invoice.vatAmount != null
                          ? money(invoice.vatAmount) : "—"}
                      </p>
                    </div>
                  </div>

                  <details className="mt-3 rounded-xl border border-border p-3 text-sm">
                    <summary className="cursor-pointer font-medium">
                      Fatura bilgileri
                    </summary>
                    <dl className="mt-3 grid gap-2 sm:grid-cols-2">
                      {[
                        ["Ad / Unvan", billing.nameortitle],
                        ["Ad Soyad", billing.fullname],
                        ["Vergi Dairesi", billing.taxoffice],
                        ["Vergi No", billing.taxnumber],
                        ["T.C. Kimlik No", billing.identitynumber],
                        ["E-posta", billing.email],
                        ["Telefon", billing.phone],
                        ["Adres", billing.address],
                        ["İl", billing.city],
                        ["İlçe", billing.district],
                      ].map(([label, value]) => (
                        <div key={label}>
                          <dt className="text-muted-foreground">{label}</dt>
                          <dd className="break-words">{value || "—"}</dd>
                        </div>
                      ))}
                    </dl>
                  </details>

                  {invoice.status === "issued" ? (
                    <div className="mt-3 text-sm">
                      <p className="font-medium text-green-700">Fatura kesildi</p>
                      <p>Numara: {invoice.invoiceNumber}</p>
                      <p>Tür: {invoice.invoiceType}</p>
                      <p>Tarih: {dateText(invoice.invoiceDate)}</p>
                    </div>
                  ) : (
                    <Button
                      className="mt-3"
                      disabled={busy}
                      onClick={() => {
                        setSelectedInvoice(invoice);
                        setInvoiceNumber("");
                        setInvoiceDate("");
                        setInvoiceType("e-arsiv");
                      }}
                    >
                      Fatura Kesildi
                    </Button>
                  )}

                  {selectedInvoice?.id === invoice.id && (
                    <form
                      className="mt-4 grid gap-3 border-t border-border pt-4"
                      onSubmit={(event) => {
                        event.preventDefault();

                        if (!window.confirm(
                          "Resmi faturayı kestiniz mi? Fatura kaydedilsin mi?"
                        )) return;

                        void runAction(async () => {
                          await request(
                            `/invoices/${invoice.id}/issue`,
                            jsonRequest("POST", {
                              invoiceNumber,
                              invoiceType,
                              invoiceDate,
                            }),
                          );
                          setSelectedInvoice(null);
                        }, "Fatura kaydedildi.");
                      }}
                    >
                      <label className="text-sm">
                        Fatura türü
                        <select
                          className={inputClass}
                          value={invoiceType}
                          onChange={e => setInvoiceType(e.target.value)}
                        >
                          <option value="e-arsiv">e-Arşiv</option>
                          <option value="e-fatura">e-Fatura</option>
                        </select>
                      </label>

                      <label className="text-sm">
                        Fatura numarası
                        <input
                          className={inputClass}
                          required
                          maxLength={50}
                          value={invoiceNumber}
                          onChange={e => setInvoiceNumber(e.target.value)}
                        />
                      </label>

                      <label className="text-sm">
                        Fatura tarihi
                        <input
                          className={inputClass}
                          type="date"
                          required
                          value={invoiceDate}
                          onChange={e => setInvoiceDate(e.target.value)}
                        />
                      </label>

                      <div className="flex flex-wrap gap-2">
                        <Button type="submit" disabled={busy}>
                          Faturayı Kaydet
                        </Button>
                        <Button
                          type="button"
                          variant="outline"
                          disabled={busy}
                          onClick={() => setSelectedInvoice(null)}
                        >
                          Vazgeç
                        </Button>
                      </div>
                    </form>
                  )}
                </div>
              );
            })}
          </div>
        )}
      </section>
    </>
  );
}
