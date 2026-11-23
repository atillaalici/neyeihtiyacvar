"use client";

import { useEffect, useRef, useState } from "react";
import { createPortal } from "react-dom";
import { apiBaseUrl } from "@/lib/api";
import { getAccessToken, getStoredUser } from "@/lib/auth";
import {
  getStoredCoordinates,
  getStoredSiteLocation,
} from "@/lib/site-location";
import { useRouter } from "next/navigation";

type District = {
  name: string;
  slug: string;
};

type City = {
  name: string;
  slug: string;
  districts: District[];
};

type Question = {
  title: string;
  options: string[];
};

type Props = {
  open: boolean;
  onClose: () => void;
  onSubmitted?: () => void;
  workId: string;
  workName: string;
  serviceGroupName?: string;
};

function questionsFor(workName: string): Question[] {
  const name = workName.toLocaleLowerCase("tr-TR");

  if (name.includes("klima") && name.includes("montaj")) {
    return [
      {
        title: "Nasıl bir hizmete ihtiyacınız var?",
        options: [
          "Yalnızca klima montajı",
          "Klima temini ve montajı",
          "Henüz karar vermedim",
        ],
      },
      {
        title: "Kaç adet klima için hizmet istiyorsunuz?",
        options: ["1 adet", "2 adet", "3 adet", "4 veya daha fazla"],
      },
    ];
  }

  if (name.includes("avize") && name.includes("montaj")) {
    return [
      {
        title: "Nasıl bir hizmete ihtiyacınız var?",
        options: [
          "Yalnızca avize montajı",
          "Avize temini ve montajı",
          "Henüz karar vermedim",
        ],
      },
      {
        title: "Kaç adet avize monte edilecek?",
        options: ["1 adet", "2 adet", "3 adet", "4 veya daha fazla"],
      },
    ];
  }

  return [
    {
      title: "Nasıl bir hizmete ihtiyacınız var?",
      options: [
        "Yalnızca hizmet",
        "Ürün temini ve hizmet",
        "Henüz karar vermedim",
      ],
    },
  ];
}

export function QuoteRequestModal({
  open,
  onClose,
  onSubmitted,
  workId,
  workName,
  serviceGroupName,
}: Props) {
  const router = useRouter();
  const [mounted, setMounted] = useState(false);
  const [confirmationMessage, setConfirmationMessage] = useState("");
  const [submitting, setSubmitting] = useState(false);
  const [submittedId, setSubmittedId] = useState("");
  const [step, setStep] = useState(0);
  const [answers, setAnswers] = useState<Record<number, string>>({});
  const [detail, setDetail] = useState("");
  const [showFullName, setShowFullName] = useState(true);
  const [contactByPhone, setContactByPhone] = useState(true);
  const [contactByWhatsapp, setContactByWhatsapp] = useState(true);
  const [contactByEmail, setContactByEmail] = useState(true);
  const [contactBySystemMessage, setContactBySystemMessage] = useState(true);
  const [cities, setCities] = useState<City[]>([]);
  const [citySlug, setCitySlug] = useState("");
  const [districtSlug, setDistrictSlug] = useState("");
  const [locationLoading, setLocationLoading] = useState(false);
  const [locationError, setLocationError] = useState("");
  const [detectingLocation, setDetectingLocation] = useState(false);
  const manualLocationSelected = useRef(false);

  useEffect(() => {
    // The portal and saved draft require browser APIs after hydration.
    // eslint-disable-next-line react-hooks/set-state-in-effect
    setMounted(true);

    const raw = sessionStorage.getItem("neyeihtiyacvar.quoteDraft");
    if (!raw) return;

    try {
      const draft = JSON.parse(raw);
      if (draft.workId !== workId) return;

      setStep(draft.step);
      setAnswers(draft.answers);
      setDetail(draft.detail);
      setShowFullName(draft.showFullName === true);
      setContactByPhone(draft.contactByPhone === true);
      setContactByWhatsapp(draft.contactByWhatsapp === true);
      setContactByEmail(draft.contactByEmail === true);
      setContactBySystemMessage(draft.contactBySystemMessage === true);
      setCitySlug(draft.citySlug);
      setDistrictSlug(draft.districtSlug);
    } catch {
      sessionStorage.removeItem("neyeihtiyacvar.quoteDraft");
    }
  }, [workId]);

  useEffect(() => {
    if (!open) return;

    const onKeyDown = (event: KeyboardEvent) => {
      if (event.key === "Escape") onClose();
    };

    window.addEventListener("keydown", onKeyDown);
    return () => window.removeEventListener("keydown", onKeyDown);
  }, [open, onClose]);

  useEffect(() => {
    if (!open) return;

    const controller = new AbortController();

    async function loadLocations() {
      setLocationLoading(true);
      setLocationError("");

      try {
        const response = await fetch(
          `${apiBaseUrl}/api/locations`,
          {
            cache: "no-store",
            signal: controller.signal,
          },
        );

        if (!response.ok) {
          throw new Error("Konum bilgileri alınamadı.");
        }

        const data: unknown = await response.json();

        if (!Array.isArray(data)) {
          throw new Error("Konum verisi beklenen biçimde değil.");
        }

        const loadedCities = data as City[];
        setCities(loadedCities);

        // Kullanıcı pencere açıkken seçim yaptıysa üzerine yazma.
        if (manualLocationSelected.current) return;

        // Mevcut taslak veya kullanıcının seçimi varsa üzerine yazma.
        const draftRaw = sessionStorage.getItem("neyeihtiyacvar.quoteDraft");
        let hasDraftLocation = false;

        if (draftRaw) {
          try {
            const draft = JSON.parse(draftRaw) as {
              workId?: string;
              citySlug?: string;
              districtSlug?: string;
            };
            hasDraftLocation =
              draft.workId === workId &&
              Boolean(draft.citySlug && draft.districtSlug);
          } catch {
            // Bozuk taslak, otomatik konum seçimini engellemez.
          }
        }

        if (!hasDraftLocation) {
          const storedLocation = getStoredSiteLocation();
          const coordinates = getStoredCoordinates();
          const user = getAccessToken() ? getStoredUser() : null;

          const deviceLocation =
            coordinates &&
            storedLocation &&
            storedLocation.latitude === coordinates.latitude &&
            storedLocation.longitude === coordinates.longitude
              ? storedLocation
              : null;

          const preferredCity =
            deviceLocation?.citySlug ?? user?.citySlug ?? "";
          const preferredDistrict =
            deviceLocation?.districtSlug ?? user?.districtSlug ?? "";

          const matchedCity = loadedCities.find(
            (item) => item.slug === preferredCity,
          );
          const matchedDistrict = matchedCity?.districts.find(
            (item) => item.slug === preferredDistrict,
          );

          if (matchedCity && matchedDistrict) {
            setCitySlug(matchedCity.slug);
            setDistrictSlug(matchedDistrict.slug);
          }
        }
      } catch (error) {
        if (controller.signal.aborted) return;

        setLocationError(
          error instanceof Error
            ? error.message
            : "Konum bilgileri yüklenemedi.",
        );
      } finally {
        if (!controller.signal.aborted) {
          setLocationLoading(false);
        }
      }
    }

    void loadLocations();

    return () => controller.abort();
  }, [open]);

  async function handleUseCurrentLocation() {
    if (detectingLocation) return;

    if (!navigator.geolocation) {
      setLocationError("Tarayıcınız konum özelliğini desteklemiyor.");
      return;
    }

    setDetectingLocation(true);
    setLocationError("");

    try {
      const position = await new Promise<GeolocationPosition>((resolve, reject) => {
        navigator.geolocation.getCurrentPosition(resolve, reject, {
          enableHighAccuracy: false,
          timeout: 12000,
          maximumAge: 60000,
        });
      });

      const params = new URLSearchParams({
        lat: String(position.coords.latitude),
        lon: String(position.coords.longitude),
      });

      const response = await fetch(
        `${apiBaseUrl}/api/recommendations/location?${params.toString()}`,
        { cache: "no-store" }
      );

      if (!response.ok) {
        throw new Error("Konum belirlenemedi.");
      }

      const result: {
        found?: boolean;
        citySlug?: string | null;
        districtSlug?: string | null;
      } = await response.json();

      if (!result.found || !result.citySlug || !result.districtSlug) {
        throw new Error("İl ve ilçe belirlenemedi. Lütfen elle seçin.");
      }

      const city = cities.find(item => item.slug === result.citySlug);
      const district = city?.districts.find(
        item => item.slug === result.districtSlug
      );

      if (!city || !district) {
        throw new Error("Konum listede bulunamadı. Lütfen elle seçin.");
      }

      setCitySlug(city.slug);
      setDistrictSlug(district.slug);
    } catch (error) {
      if (typeof error === "object" && error !== null && "code" in error && typeof error.code === "number" && [1, 2, 3].includes(error.code)) {
        const messages: Record<number, string> = {
          1: "Konum izni verilmedi. Tarayıcı ayarlarından izin verebilirsiniz.",
          2: "Telefon konumu belirleyemedi. GPS ve konum hizmetlerini kontrol edin.",
          3: "Konum belirleme süresi doldu. Tekrar deneyin.",
        };
        setLocationError(
          messages[error.code] ?? "Konum alınamadı. İl ve ilçeyi elle seçebilirsiniz."
        );
      } else {
        setLocationError(
          error instanceof Error
            ? error.message
            : "Konum alınamadı. İl ve ilçeyi elle seçebilirsiniz."
        );
      }
    } finally {
      setDetectingLocation(false);
    }
  }

  if (!mounted || !open) return null;

  const questions = questionsFor(workName);
  const finished = step >= questions.length;
  const summaryStep = step === questions.length + 1;
  const question = questions[step];
  const selectedCity = cities.find(
    (city) => city.slug === citySlug,
  );
  const districts = selectedCity?.districts ?? [];
  const progress = Math.min(
    100,
    Math.round(((step + 1) / (questions.length + 2)) * 100),
  );

  return createPortal(
    <div
      className="fixed inset-0 z-[200] flex items-center justify-center bg-black/60 sm:p-5"
      role="presentation"
    >
      <div
        role="dialog"
        aria-modal="true"
        aria-labelledby="quote-modal-title"
        className="flex h-dvh w-full flex-col bg-white text-slate-900 shadow-2xl sm:h-auto sm:max-h-[90dvh] sm:max-w-xl sm:rounded-2xl"
      >
        <header className="shrink-0 border-b border-slate-200 px-3 py-2 sm:px-5 sm:py-4">
          <div className="flex items-center justify-between gap-3">
            <div>
              <h2 id="quote-modal-title" className="font-bold">
                {workName}
              </h2>
              {serviceGroupName ? (
                <p className="text-xs text-slate-500">{serviceGroupName}</p>
              ) : null}
            </div>
            <button
              type="button"
              onClick={onClose}
              aria-label="Pencereyi kapat"
              className="rounded-lg px-3 py-2 hover:bg-slate-100"
            >
              ✕
            </button>
          </div>
          <div className="mt-2 h-1 overflow-hidden rounded-full bg-slate-100 sm:mt-4">
            <div
              className="h-full rounded-full bg-orange-600 transition-all"
              style={{ width: `${progress}%` }}
            />
          </div>
        </header>

        <main className="min-h-0 flex-1 overflow-y-auto overscroll-contain px-3 py-3 sm:px-5 sm:py-7">
          {summaryStep ? (
            <div className="space-y-2 sm:space-y-5">
              <h3 className="text-sm font-bold sm:text-xl">
                Teklif Talebi Özeti
              </h3>

              <div className="rounded-lg border border-slate-200 p-2 sm:rounded-xl sm:p-4">
                <p className="text-xs text-slate-500">
                  Seçilen Hizmet
                </p>
                <p className="font-semibold">{workName}</p>
              </div>

              {questions.map((item, index) => (
                <div
                  key={index}
                  className="rounded-lg border border-slate-200 p-2 sm:rounded-xl sm:p-4"
                >
                  <p className="text-xs text-slate-500">
                    {item.title}
                  </p>
                  <p className="mt-0.5 text-xs font-medium sm:text-sm">
                    {answers[index] ?? "Belirtilmedi"}
                  </p>
                </div>
              ))}

              {submittedId ? (
                <div
                  role="status"
                  className="rounded-xl border border-green-200 bg-green-50 p-4"
                >
                  <p className="font-semibold text-green-800">
                    Teklif talebiniz başarıyla kaydedildi.
                  </p>
                  <p className="mt-2 text-xs text-slate-600">
                    Talep Numaranız
                  </p>
                  <p className="break-all font-mono text-sm font-semibold text-slate-900">
                    {submittedId}
                  </p>
                </div>
              ) : null}

              {detail.trim() ? (
                <div className="rounded-lg border border-slate-200 p-2 sm:rounded-xl sm:p-4">
                  <p className="text-xs text-slate-500">
                    Detaylı Açıklama
                  </p>
                  <p className="mt-0.5 whitespace-pre-wrap break-words text-xs sm:text-sm">
                    {detail}
                  </p>
                </div>
              ) : null}

              <div className="rounded-lg border border-slate-200 p-2 sm:rounded-xl sm:p-4">
                <p className="text-xs text-slate-500">
                  Hizmet Konumu
                </p>
                <p className="font-semibold">
                  {selectedCity?.name} / {
                    districts.find(
                      (district) => district.slug === districtSlug
                    )?.name
                  }
                </p>
              </div>

              <section className="space-y-4 rounded-lg border border-slate-200 p-2 sm:rounded-xl sm:p-4">
                <h4 className="font-semibold">Gizlilik ve İletişim Tercihleri</h4>

                <label className="flex items-start gap-2 text-xs sm:gap-3 sm:text-sm">
                  <input
                    type="checkbox"
                    checked={showFullName}
                    onChange={(event) => setShowFullName(event.target.checked)}
                    className="mt-0.5"
                  />
                  <span>Adım ve soyadım işletmelere tam olarak gösterilsin.</span>
                </label>

                <p className="text-xs text-slate-500">
                  Bu seçeneği işaretlemezseniz yalnızca adınızın ve
                  soyadınızın baş harfleri gösterilir.
                </p>

                <div className="border-t border-slate-200 pt-2 sm:pt-4">
                  <p className="mb-2 text-xs font-semibold sm:mb-3 sm:text-sm">
                    İşletmeler benimle hangi yollarla iletişime geçebilir?
                  </p>

                  <div className="grid grid-cols-2 gap-2 sm:grid-cols-1">
                  {[
                    {
                      label: "Telefon",
                      checked: contactByPhone,
                      onChange: setContactByPhone,
                    },
                    {
                      label: "WhatsApp",
                      checked: contactByWhatsapp,
                      onChange: setContactByWhatsapp,
                    },
                    {
                      label: "E-posta",
                      checked: contactByEmail,
                      onChange: setContactByEmail,
                    },
                    {
                      label: "Platform içi mesajlaşma",
                      checked: contactBySystemMessage,
                      onChange: setContactBySystemMessage,
                    },
                  ].map((item) => (
                    <label
                      key={item.label}
                      className="flex items-center gap-2 text-xs sm:gap-3 sm:text-sm"
                    >
                      <input
                        type="checkbox"
                        checked={item.checked}
                        onChange={(event) => item.onChange(event.target.checked)}
                      />
                      <span>{item.label}</span>
                    </label>
                  ))}
                  </div>
                </div>

                <p className="text-xs text-slate-500">
                  İletişim bilgileriniz yalnızca izin verdiğiniz kanallarda,
                  geçerli teklif gönderen işletmelerle paylaşılır.
                  Teklif geri çekildiğinde erişim kaldırılır.
                </p>
              </section>

              <p className="text-xs text-slate-500">
                Talebiniz henüz gönderilmedi.
              </p>
              {confirmationMessage ? (
                <p role="status" className="rounded-xl border border-orange-200 bg-orange-50 p-3 text-sm text-orange-800">
                  {confirmationMessage}
                </p>
              ) : null}
            </div>
          ) : finished ? (
            <div className="space-y-2 sm:space-y-4">
              <h3 className="text-base font-bold sm:text-xl">
                Hizmet nerede yapılacak?
              </h3>
              <p className="text-sm text-slate-600">
                Teklif talebinizin doğru bölgedeki işletmelere
                ulaşabilmesi için il ve ilçenizi seçin.
              </p>

              <div className="grid grid-cols-2 gap-2">
<div className="min-w-0 space-y-1">
                <label
                  htmlFor="quote-city"
                  className="block text-sm font-semibold"
                >
                  İl
                </label>
                <select
                  id="quote-city"
                  value={citySlug}
                  disabled={locationLoading}
                  onChange={(event) => {
                    manualLocationSelected.current = true;
                    setCitySlug(event.target.value);
                    setDistrictSlug("");
                  }}
                  className="w-full rounded-lg border border-slate-200 bg-white px-2 py-2 text-sm"
                >
                  <option value="">İl seçiniz</option>
                  {cities.map((city) => (
                    <option key={city.slug} value={city.slug}>
                      {city.name}
                    </option>
                  ))}
                </select>
              </div>

              <div className="min-w-0 space-y-1">
                <label
                  htmlFor="quote-district"
                  className="block text-sm font-semibold"
                >
                  İlçe
                </label>
                <select
                  id="quote-district"
                  value={districtSlug}
                  disabled={!citySlug || locationLoading}
                  onChange={(event) => {
                    manualLocationSelected.current = true;
                    setDistrictSlug(event.target.value);
                  }}
                  className="w-full rounded-lg border border-slate-200 bg-white px-2 py-2 text-sm disabled:opacity-50"
                >
                  <option value="">İlçe seçiniz</option>
                  {districts.map((district) => (
                    <option
                      key={district.slug}
                      value={district.slug}
                    >
                      {district.name}
                    </option>
                  ))}
                </select>
              </div>

              </div>

              <button
                type="button"
                onClick={() => void handleUseCurrentLocation()}
                disabled={detectingLocation || locationLoading}
                className="flex w-full items-center justify-center gap-2 rounded-lg border border-slate-200 bg-slate-50 px-3 py-2 text-xs font-medium text-slate-600 transition hover:bg-slate-100 disabled:opacity-50 sm:hidden"
              >
                <span aria-hidden="true">⌖</span>
                {detectingLocation
                  ? "Konum belirleniyor..."
                  : "Mevcut Konumumu Kullan"}
              </button>

              {locationLoading ? (
                <p className="text-sm text-slate-500">
                  Konum bilgileri yükleniyor...
                </p>
              ) : null}

              {locationError ? (
                <p role="alert" className="text-sm text-red-600">
                  {locationError}
                </p>
              ) : null}

              <p className="text-xs text-slate-500">
                Henüz teklif talebi oluşturulmadı.
              </p>
            </div>
          ) : (
            <div className="space-y-3 sm:space-y-5">
              <p className="text-xs font-semibold uppercase tracking-wide text-orange-700">
                Soru {step + 1} / {questions.length}
              </p>
              <h3 className="text-base font-bold sm:text-xl">{question.title}</h3>
              <div className={
                  step === 1
                    ? "grid grid-cols-2 gap-2 sm:grid-cols-4"
                    : "space-y-3"
                }>
                {question.options.map((option) => (
                  <label
                    key={option}
                    className={`flex cursor-pointer rounded-xl border text-sm transition ${
                      step === 1
                        ? "min-h-10 items-center justify-center rounded-lg px-2 py-2 text-center text-xs font-medium"
                        : "min-h-10 items-center px-3 py-2 text-left sm:min-h-12 sm:p-4"
                    } ${
                      answers[step] === option
                        ? "border-orange-300 bg-orange-50/70 font-medium text-orange-700"
                        : "border-slate-200 hover:border-orange-400"
                    }`}
                  >
                    <input
                      type="radio"
                      name={`quote-question-${step}`}
                      value={option}
                      checked={answers[step] === option}
                      onChange={() =>
                        setAnswers((current) => ({
                          ...current,
                          [step]: option,
                        }))
                      }
                      className="sr-only"
                    />
                    <span>{option}</span>
                  </label>
                ))}
              </div>

              {step === questions.length - 1 ? (
                <div className="space-y-1 pt-1 sm:space-y-2 sm:pt-3">
                  <label
                    htmlFor="quote-detail"
                    className="block text-sm font-semibold"
                  >
                    Detaylı Açıklama
                    <span className="ml-1 font-normal text-slate-500">
                      (İsteğe bağlı)
                    </span>
                  </label>
                  <textarea
                    id="quote-detail"
                    value={detail}
                    onChange={(event) => setDetail(event.target.value)}
                    rows={3}
                    maxLength={2000}
                    placeholder="İhtiyacınızla ilgili ek bilgileri buraya yazabilirsiniz..."
                    className="w-full resize-y rounded-lg border border-slate-200 px-3 py-2 text-sm outline-none focus:border-orange-500"
                  />
                  <p className="text-right text-xs text-slate-500">
                    {detail.length}/2000
                  </p>
                </div>
              ) : null}
            </div>
          )}
        </main>

        <footer className="flex shrink-0 gap-2 border-t border-slate-200 p-2.5 sm:gap-3 sm:p-5">
          <button
            type="button"
            onClick={() => setStep((current) => Math.max(0, current - 1))}
            disabled={step === 0}
            className="rounded-lg border border-slate-200 px-4 py-2 text-sm font-semibold disabled:opacity-40"
          >
            Geri
          </button>
          {summaryStep ? (
            <button
              type="button"
              onClick={async () => {
                if (submitting || submittedId) return;

                setConfirmationMessage("");

                const draft = {
                  workId,
                  workName,
                  serviceGroupName,
                  step,
                  answers,
                  detail,
                  citySlug,
                  districtSlug,
                  showFullName,
                  contactByPhone,
                  contactByWhatsapp,
                  contactByEmail,
                  contactBySystemMessage,
                };

                sessionStorage.setItem(
                  "neyeihtiyacvar.quoteDraft",
                  JSON.stringify(draft),
                );

                const token = getAccessToken();

                if (!token) {
                  router.push(
                    `/giris?returnUrl=${encodeURIComponent("/?quoteResume=1")}`,
                  );
                  return;
                }

                const description = [
                  ...questions.map(
                    (item, index) =>
                      `${item.title}: ${answers[index] ?? "Belirtilmedi"}`,
                  ),
                  detail.trim()
                    ? `Detaylı Açıklama: ${detail.trim()}`
                    : "",
                ]
                  .filter(Boolean)
                  .join("\n");

                if (description.length > 2000) {
                  setConfirmationMessage(
                    "Açıklama 2000 karakter sınırını aşıyor. Lütfen detaylı açıklamayı kısaltın.",
                  );
                  return;
                }

                setSubmitting(true);

                try {
                  const response = await fetch(
                    `${apiBaseUrl}/api/needs`,
                    {
                      method: "POST",
                      headers: {
                        "Content-Type": "application/json",
                        Authorization: `Bearer ${token}`,
                      },
                      body: JSON.stringify({
                        title: workName,
                        description,
                        categorySlug: "",
                        serviceSlug: "",
                        categoryLibraryWorkId: workId,
                        citySlug,
                        districtSlug,
                        trackingDuration: "1-month",
                        contactPreferencesSet: true,
                        showFullName,
                        contactByPhone,
                        contactByWhatsapp,
                        contactByEmail,
                        contactBySystemMessage,
                      }),
                    },
                  );

                  const result = await response.json();

                  if (!response.ok) {
                    if (response.status === 403 &&
                        result?.code === "verification_required") {
                      setConfirmationMessage(
                        "Talep oluşturmak için önce e-posta adresinizi doğrulamanız gerekiyor.",
                      );
                    } else {
                      setConfirmationMessage(
                        result?.message ||
                          "Talep kaydedilemedi. Lütfen tekrar deneyin.",
                      );
                    }
                    return;
                  }

                  if (!result?.id) {
                    setConfirmationMessage(
                      "Sunucudan talep numarası alınamadı. İşlemi tekrar denemeden önce taleplerinizi kontrol edin.",
                    );
                    return;
                  }

                  setSubmittedId(result.id);
                  sessionStorage.removeItem(
                    "neyeihtiyacvar.quoteDraft",
                  );
                  onSubmitted?.();
                  onClose();
                  router.push("/taleplerim");
                } catch {
                  setConfirmationMessage(
                    "Sunucuya ulaşılamadı. Lütfen bağlantınızı kontrol edin.",
                  );
                } finally {
                  setSubmitting(false);
                }
              }}
              disabled={submitting || Boolean(submittedId)}
              className="flex-1 rounded-lg bg-orange-600 px-4 py-2 text-sm font-semibold text-white disabled:opacity-50"
            >
              {submitting ? "Kaydediliyor..." : submittedId ? "Talep Kaydedildi" : "Talebi Onayla"}
            </button>
          ) : finished ? (
            <button
              type="button"
              onClick={() => {
                if (!citySlug || !districtSlug) return;
                setStep(questions.length + 1);
              }}
              disabled={!citySlug || !districtSlug}
              className="flex-1 rounded-lg bg-orange-600 px-4 py-2 text-sm font-semibold text-white disabled:opacity-40"
            >
              Devam
            </button>
          ) : (
            <button
              type="button"
              disabled={!answers[step]}
              onClick={() => setStep((current) => current + 1)}
              className="flex-1 rounded-lg bg-orange-600 px-4 py-2 text-sm font-semibold text-white disabled:opacity-40"
            >
              Devam
            </button>
          )}
        </footer>
      </div>
    </div>,
    document.body,
  );
}
