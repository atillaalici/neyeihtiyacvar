"use client";

import { useEffect, useRef, useState } from "react";
import type { FormEvent, ReactNode } from "react";
import dynamic from "next/dynamic";
import { useRouter } from "next/navigation";
import { adminFetch } from "@/lib/admin-api";
import { apiBaseUrl } from "@/lib/api";
import { RegistrationServiceSelector } from "@/components/auth/RegistrationServiceSelector";
import type { ABCSelection } from "@/components/auth/CategoryABCSelector";
import BusinessPhotoEditor from "@/components/account/BusinessPhotoEditor";

const BusinessLocationMap = dynamic(
  () => import("@/components/location/BusinessLocationMap"),
  { ssr: false }
);

type MembershipPlan = {
  id: string;
  code: string;
  name: string;
  description: string;
  annualPrice: number;
  effectiveAnnualPrice: number;
  serviceLimit: number;
  workLimit: number | null;
  features: {
    mapVisibility: boolean;
    photoEnabled: boolean;
    videoEnabled: boolean;
    featuredBadgeEnabled: boolean;
    searchPriorityEnabled: boolean;
    advancedStatisticsEnabled: boolean;
    catalogCampaignEnabled: boolean;
    prioritySupportEnabled: boolean;
  };
};

type CatalogCategory = {
  id: string;
  name: string;
  services: {
    id: string;
    name: string;
    works: { id: string; name: string }[];
  }[];
};

type City = {
  slug: string;
  name: string;
  districts: { slug: string; name: string }[];
};

const inputClass =
  "w-full rounded-lg border border-slate-300 bg-white px-3 py-2.5 text-base outline-none focus:border-blue-600 focus:ring-2 focus:ring-blue-100";

function Section({
  title,
  description,
  children,
}: {
  title: string;
  description?: string;
  children: ReactNode;
}) {
  return (
    <section className="border-b border-slate-200 py-7">
      <h2 className="text-xl font-bold text-[#102c50]">{title}</h2>
      {description && (
        <p className="mt-1 text-sm text-slate-500">{description}</p>
      )}
      <div className="mt-5">{children}</div>
    </section>
  );
}

function Field({
  label,
  children,
}: {
  label: string;
  children: ReactNode;
}) {
  return (
    <label className="flex min-w-0 flex-col gap-2">
      <span className="text-sm font-semibold text-slate-700">
        {label}
      </span>
      {children}
    </label>
  );
}

function PhotoPreview({ file }: { file: File }) {
  const previewRef = useRef<HTMLImageElement>(null);

  useEffect(() => {
    const image = previewRef.current;
    if (!image) return;

    const objectUrl = URL.createObjectURL(file);
    image.src = objectUrl;

    return () => {
      image.removeAttribute("src");
      URL.revokeObjectURL(objectUrl);
    };
  }, [file]);

  return (
    <img
      ref={previewRef}
      alt="İşletme fotoğrafı önizlemesi"
      className="mb-3 aspect-[3/2] w-full rounded-md object-cover"
    />
  );
}

export function AdminCompleteBusinessForm() {
  const router = useRouter();
  const submittingRef = useRef(false);
  const photoInputRef = useRef<HTMLInputElement | null>(null);

  const [plans, setPlans] = useState<MembershipPlan[]>([]);
  const [cities, setCities] = useState<City[]>([]);
  const [catalog, setCatalog] = useState<CatalogCategory[]>([]);

  const [planId, setPlanId] = useState("");
  const [citySlug, setCitySlug] = useState("");
  const [districtSlug, setDistrictSlug] = useState("");
  const [showPassword, setShowPassword] = useState(false);
  const [billingEnabled, setBillingEnabled] = useState(true);
  const [billingType, setBillingType] = useState("individual");

  const [ownerName, setOwnerName] = useState("");
  const [ownerEmail, setOwnerEmail] = useState("");
  const [ownerPhone, setOwnerPhone] = useState("");
  const [businessName, setBusinessName] = useState("");

  const [manualFields, setManualFields] =
    useState<Record<string, string>>({});

  function editableField(name: string, automaticValue: string) {
    return {
      value: manualFields[name] ?? automaticValue,
      onChange: (event: React.ChangeEvent<HTMLInputElement | HTMLTextAreaElement>) => {
        const value = event.target.value;
        setManualFields(current => ({
          ...current,
          [name]: value,
        }));
      },
    };
  }

  const [selection, setSelection] = useState<ABCSelection>({
    categoryServiceIds: [],
    categoryLibraryWorkIds: [],
  });

  const [latitude, setLatitude] = useState<number | null>(null);
  const [longitude, setLongitude] = useState<number | null>(null);
  const [publicAddress, setPublicAddress] = useState("");

  const [photos, setPhotos] = useState<File[]>([]);
  const [editingPhoto, setEditingPhoto] = useState<File | null>(null);
  const [createdId, setCreatedId] = useState<string | null>(null);
  const [uploadedCount, setUploadedCount] = useState(0);
  const [photoUploadError, setPhotoUploadError] = useState("");

  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState("");

  const selectedPlan = plans.find(p => p.id === planId);
  const selectedCity = cities.find(c => c.slug === citySlug);
  const selectedDistrict = selectedCity?.districts.find(
    d => d.slug === districtSlug
  );

  const workLimit = selectedPlan
    ? selectedPlan.workLimit
    : 0;

  useEffect(() => {
    const controller = new AbortController();

    async function load() {
      try {
        const responses = await Promise.all([
          fetch(`${apiBaseUrl}/api/membership-plans`, {
            cache: "no-store",
            signal: controller.signal,
          }),
          fetch(`${apiBaseUrl}/api/locations`, {
            cache: "no-store",
            signal: controller.signal,
          }),
          fetch(`${apiBaseUrl}/api/categories/tree`, {
            cache: "no-store",
            signal: controller.signal,
          }),
        ]);

        if (responses.some(response => !response.ok))
          throw new Error("Form bilgileri alınamadı.");

        const [planData, cityData, catalogData] =
          await Promise.all(responses.map(response => response.json()));

        if (!Array.isArray(planData) ||
            !Array.isArray(cityData) ||
            !Array.isArray(catalogData))
          throw new Error("Form verileri geçersiz.");

        if (planData.some(plan =>
          !plan ||
          !Number.isInteger(plan.serviceLimit) ||
          plan.serviceLimit < 1 ||
          (plan.workLimit !== null &&
            (!Number.isInteger(plan.workLimit) ||
              plan.workLimit < 1 ||
              plan.workLimit > 2147483647))))
          throw new Error("Paket hizmet kapasitesi geçersiz.");

        if (!controller.signal.aborted) {
          if (planData.length !== 1 || planData[0].code !== "kobi")
            throw new Error("KOBİ üyeliği şu anda kullanılamıyor.");

          setPlans(planData);
          setPlanId(planData[0].id);
          setCities(cityData);
          setCatalog(catalogData);
        }
      } catch (err) {
        if (!controller.signal.aborted)
          setError(err instanceof Error
            ? err.message : "Form bilgileri yüklenemedi.");
      } finally {
        if (!controller.signal.aborted)
          setLoading(false);
      }
    }

    void load();
    return () => controller.abort();
  }, []);

  async function uploadPhotos(providerId: string) {
    setPhotoUploadError("");

    for (let index = 0; index < photos.length; index++) {
      try {
        const formData = new FormData();
        formData.append("file", photos[index]);

        const response = await adminFetch(
          `${apiBaseUrl}/api/admin/providers/${providerId}/images`,
          {
            method: "POST",
            body: formData,
          }
        );

        if (!response.ok) {
          const data = await response.json().catch(() => null);
          throw new Error(
            data?.message || "Fotoğraf yüklenemedi."
          );
        }

        setUploadedCount(index + 1);
      } catch (err) {
        setPhotoUploadError(
          `${index + 1}. fotoğraf: ${
            err instanceof Error ? err.message : "Yükleme hatası."
          } İşletme kaydedildi. Fotoğraf yönetiminden devam edin.`
        );
        return;
      }
    }

    if (photos.length > 0) {
      try {
        const response = await adminFetch(
          `${apiBaseUrl}/api/admin/providers/${providerId}/images/cover/0`,
          { method: "PUT" }
        );

        if (!response.ok)
          throw new Error("Kapak fotoğrafı belirlenemedi.");
      } catch {
        setPhotoUploadError(
          "Fotoğraflar yüklendi. Kapak fotoğrafını işletme yönetiminden kontrol edin."
        );
      }
    }
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    if (submittingRef.current || createdId) return;

    setError("");

    if (!selectedPlan) {
      setError("Üyelik paketi seçin.");
      return;
    }

    if (!citySlug || !districtSlug) {
      setError("İl ve ilçe seçin.");
      return;
    }

    const form = new FormData(event.currentTarget);
    const value = (name: string) =>
      String(form.get(name) ?? "").trim();

    const password = String(form.get("password") ?? "");
    const passwordConfirmation =
      String(form.get("passwordConfirmation") ?? "");

    if (password !== passwordConfirmation) {
      setError("Şifreler eşleşmiyor.");
      return;
    }

    const services = catalog.flatMap(c => c.services);

    const slots = selection.categoryServiceIds.map(
      (serviceId, slotIndex) => ({
        slotIndex,
        categoryServiceId: serviceId,
        categoryLibraryWorkIds:
          services.find(s => s.id === serviceId)?.works
            .filter(w => selection.categoryLibraryWorkIds.includes(w.id))
            .map(w => w.id) ?? [],
      })
    );

    if (!slots.length ||
        slots.length > selectedPlan.serviceLimit ||
        slots.some(s =>
          !s.categoryLibraryWorkIds.length ||
          (workLimit !== null &&
            s.categoryLibraryWorkIds.length > workLimit))) {
      setError("ABC hizmet seçimlerini ve paket sınırlarını kontrol edin.");
      return;
    }

    if (editingPhoto) {
      setError("Önce fotoğraf düzenleme işlemini tamamlayın.");
      return;
    }

    if (photos.length > 0 && !selectedPlan.features.photoEnabled) {
      setError("Seçilen paket fotoğraf yüklemeye izin vermiyor.");
      return;
    }

    const expiry = value("membershipExpiresAt");

    const payload = {
      ownerName: value("ownerName"),
      email: value("email"),
      phoneNumber: value("phoneNumber"),
      password,
      passwordConfirmation,
      planId,
      membershipExpiresAtUtc: expiry
        ? new Date(expiry).toISOString() : null,
      businessName: value("businessName"),
      shortDescription: value("shortDescription"),
      description: value("description"),
      citySlug,
      districtSlug,
      publicPhone: value("publicPhone"),
      publicWhatsapp: value("publicWhatsapp"),
      publicAddress,
      latitude,
      longitude,
      workingHours: value("workingHours"),
      experienceYears: value("experienceYears")
        ? Number(value("experienceYears")) : null,
      emergencyService: form.has("emergencyService"),
      onsiteService: form.has("onsiteService"),
      notifyByEmail: form.has("notifyByEmail"),
      notifyBySms: form.has("notifyBySms"),
      notifyByWhatsapp: form.has("notifyByWhatsapp"),
      notifyByPush: form.has("notifyByPush"),
      slots,
      billing: billingEnabled ? {
        billingType,
        nameOrTitle: value("billingNameOrTitle"),
        fullName: value("billingFullName"),
        taxOffice: value("billingTaxOffice"),
        identityNumber: value("billingIdentityNumber"),
        taxNumber: value("billingTaxNumber"),
        email: value("billingEmail"),
        phone: value("billingPhone"),
        address: value("billingAddress"),
        city: value("billingCity"),
        district: value("billingDistrict"),
      } : null,
    };

    submittingRef.current = true;
    setSaving(true);

    try {
      const response = await adminFetch(
        `${apiBaseUrl}/api/admin/providers/create-complete`,
        {
          method: "POST",
          headers: { "Content-Type": "application/json" },
          body: JSON.stringify(payload),
        }
      );

      const data = await response.json().catch(() => null);

      if (!response.ok) {
        const details = data?.errors
          ? Object.values(data.errors).flat().join(" ")
          : "";

        throw new Error(
          details || data?.message || "İşletme oluşturulamadı."
        );
      }

      if (!data?.id)
        throw new Error("Kayıt sonucu doğrulanamadı. İşletme listesini kontrol edin.");

      setCreatedId(data.id);
      await uploadPhotos(data.id);
    } catch (err) {
      setError(err instanceof Error
        ? err.message : "Kayıt işlemi başarısız.");
    } finally {
      submittingRef.current = false;
      setSaving(false);
    }
  }

  if (loading)
    return <div className="p-8">Form bilgileri yükleniyor...</div>;

  return (
    <form onSubmit={handleSubmit}
      className="w-full min-w-0 px-4 py-4 lg:px-8">

      <fieldset disabled={saving || Boolean(createdId)}
        className="min-w-0">

        <Section title="1. İşletme Sahibi ve Giriş Bilgileri"
          description="İşletme sahibinin sisteme giriş yapacağı hesap bilgileri.">

          <div className="grid gap-5 md:grid-cols-2 xl:grid-cols-3">
            <Field label="Adı Soyadı *">
              <input name="ownerName"
                  value={ownerName} onChange={e => setOwnerName(e.target.value)} required maxLength={150}
                className={inputClass} />
            </Field>

            <Field label="E-posta Adresi *">
              <input name="email"
                  value={ownerEmail} onChange={e => setOwnerEmail(e.target.value)} type="email" required
                maxLength={254} className={inputClass} />
            </Field>

            <Field label="Cep Telefonu *">
              <input name="phoneNumber"
                  value={ownerPhone} onChange={e => setOwnerPhone(e.target.value)} type="tel" required
                placeholder="05XX XXX XX XX"
                maxLength={20} className={inputClass} />
            </Field>

            <Field label="Giriş Şifresi *">
              <input name="password" required
                type={showPassword ? "text" : "password"}
                minLength={6} maxLength={128}
                autoComplete="new-password"
                className={inputClass} />
            </Field>

            <Field label="Şifre Tekrarı *">
              <input name="passwordConfirmation" required
                type={showPassword ? "text" : "password"}
                minLength={6} maxLength={128}
                autoComplete="new-password"
                className={inputClass} />
            </Field>

            <label className="flex items-center gap-3 self-end py-3">
              <input type="checkbox" checked={showPassword}
                onChange={e => setShowPassword(e.target.checked)} />
              Şifreyi göster
            </label>
          </div>

          <p className="mt-3 text-sm text-slate-500">
            Şifre en az 6 karakter olmalıdır.
          </p>

          <div className="mt-4 rounded-lg bg-emerald-50 p-4 text-sm text-emerald-800">
            Yönetici tarafından oluşturulan hesabın e-posta ve telefon
            bilgileri doğrulanmış olarak kaydedilecektir.
          </div>
        </Section>

        <Section title="2. Üyelik Paketi ve Süresi"
          description="Seçilen paketin tüm hakları ödeme işlemi olmadan tanımlanır.">

          <div className="grid gap-5">
            {plans.map(plan => (
              <label key={plan.id}
                className={`cursor-pointer rounded-xl border-2 p-5 transition ${
                  planId === plan.id
                    ? "border-blue-600 bg-blue-50"
                    : "border-slate-200 bg-white"
                }`}>
                <div className="flex items-center justify-between gap-3">
                  <span className="text-xl font-bold text-[#102c50]">
                    {plan.name}
                  </span>
                  <input type="radio" name="planId"
                    value={plan.id} required
                    checked={planId === plan.id}
                    onChange={() => setPlanId(plan.id)} />
                </div>

                <p className="mt-3 text-sm text-slate-600">
                  {plan.description}
                </p>

                <p className="mt-4 font-semibold">
                  {plan.serviceLimit} hizmet grubu
                </p>

                <p className="mt-1 text-sm text-slate-600">
                  {plan.workLimit === null
                    ? "Grup başına sınırsız iş"
                    : `Grup başına ${plan.workLimit} iş`}
                </p>

                <div className="mt-4 space-y-2 text-sm">
                  {[
                    ["Haritada görünme", plan.features.mapVisibility],
                    ["Fotoğraf ekleme", plan.features.photoEnabled],
                    ["Video ekleme", plan.features.videoEnabled],
                    ["Öne çıkan işletme", plan.features.featuredBadgeEnabled],
                    ["Arama önceliği", plan.features.searchPriorityEnabled],
                    ["Gelişmiş istatistik", plan.features.advancedStatisticsEnabled],
                    ["Katalog ve kampanya", plan.features.catalogCampaignEnabled],
                    ["Öncelikli destek", plan.features.prioritySupportEnabled],
                  ].map(([label, enabled]) => (
                    <div key={String(label)}
                      className={enabled
                        ? "text-emerald-700"
                        : "text-slate-400"}>
                      {enabled ? "✓" : "—"} {label}
                    </div>
                  ))}
                </div>
              </label>
            ))}
          </div>

          <div className="mt-6 grid gap-5 md:grid-cols-2">
            <Field label="Üyelik Başlangıcı">
              <input readOnly value="İşletmenin oluşturulduğu tarih"
                className={inputClass} />
            </Field>

            <Field label="Üyelik Bitiş Tarihi">
              <input type="datetime-local" name="membershipExpiresAt"
                className={inputClass} />
            </Field>
          </div>

          <p className="mt-3 text-sm text-slate-500">
            Bitiş tarihi boş bırakılırsa üyelik bir yıl geçerli olacaktır.
            Muhasebede tahsilat veya otomatik fatura oluşturulmayacaktır.
          </p>
        </Section>

        <Section title="3. İşletme Bilgileri">
          <div className="grid gap-5 md:grid-cols-2">
            <Field label="İşletme Adı *">
              <input name="businessName"
                  value={businessName} onChange={e => setBusinessName(e.target.value)} required
                maxLength={200} className={inputClass} />
            </Field>

            <Field label="Deneyim Yılı">
              <input name="experienceYears" type="number"
                min={0} step={1} className={inputClass} />
            </Field>

            <div className="md:col-span-2">
              <Field label="Kısa Açıklama * (En fazla 300 karakter)">
                <textarea name="shortDescription" required
                  maxLength={300} rows={3}
                  className={inputClass} />
              </Field>
            </div>

            <div className="md:col-span-2">
              <Field label="İşletme Hakkında">
                <textarea name="description" maxLength={4000}
                  rows={6} className={inputClass} />
              </Field>
            </div>

            <Field label="İşletme Telefonu">
              <input name="publicPhone"
                  {...editableField("publicPhone", ownerPhone)} type="tel"
                maxLength={30} className={inputClass} />
            </Field>

            <Field label="WhatsApp Numarası">
              <input name="publicWhatsapp"
                  {...editableField("publicWhatsapp", ownerPhone)} type="tel"
                maxLength={30} className={inputClass} />
            </Field>

            <div className="md:col-span-2">
              <Field label="Çalışma Saatleri">
                <input name="workingHours" maxLength={500}
                  placeholder="Pazartesi - Cumartesi 08:00 - 18:00"
                  className={inputClass} />
              </Field>
            </div>

            <label className="flex items-center gap-3">
              <input type="checkbox" name="emergencyService" />
              Acil servis hizmeti
            </label>

            <label className="flex items-center gap-3">
              <input type="checkbox" name="onsiteService" />
              Yerinde hizmet
            </label>
          </div>
        </Section>

        <Section title="4. Kategori ve Hizmet Seçimi"
          description="İşletmenin hizmet verdiği alanları ABC kategori kütüphanesinden seçin.">

          {selectedPlan ? (
            <>
              <div className="mb-5 rounded-lg bg-slate-50 p-4 text-sm">
                <strong>{selectedPlan.name}</strong>
                {" — "}
                {selection.categoryServiceIds.length} /
                {" "}{selectedPlan.serviceLimit} hizmet grubu seçildi.
              </div>

              <RegistrationServiceSelector
                value={selection}
                onChange={setSelection}
                serviceLimit={selectedPlan.serviceLimit}
                workLimit={workLimit}
              />
            </>
          ) : (
            <p className="text-sm text-slate-500">
              Hizmet seçimi yapmak için önce üyelik paketi seçin.
            </p>
          )}
        </Section>

        <Section title="5. Adres ve Harita Konumu">
          <div className="grid gap-5 md:grid-cols-2">
            <Field label="İl *">
              <select required value={citySlug}
                className={inputClass}
                onChange={e => {
                  setCitySlug(e.target.value);
                  setDistrictSlug("");
                  setLatitude(null);
                  setLongitude(null);
                }}>
                <option value="">İl seçin</option>
                {cities.map(city => (
                  <option key={city.slug} value={city.slug}>
                    {city.name}
                  </option>
                ))}
              </select>
            </Field>

            <Field label="İlçe *">
              <select required value={districtSlug}
                disabled={!selectedCity}
                className={inputClass}
                onChange={e => {
                  setDistrictSlug(e.target.value);
                  setLatitude(null);
                  setLongitude(null);
                }}>
                <option value="">İlçe seçin</option>
                {selectedCity?.districts.map(district => (
                  <option key={district.slug} value={district.slug}>
                    {district.name}
                  </option>
                ))}
              </select>
            </Field>

            <div className="md:col-span-2">
              <Field label="Açık Adres">
                <textarea value={publicAddress}
                  onChange={e => setPublicAddress(e.target.value)}
                  maxLength={500} rows={3}
                  className={inputClass} />
              </Field>
            </div>
          </div>

          {selectedCity && selectedDistrict && (
            <div className="mt-6">
              <BusinessLocationMap
                latitude={latitude}
                longitude={longitude}
                cityName={selectedCity.name}
                districtName={selectedDistrict.name}
                onChange={location => {
                  setLatitude(location.latitude);
                  setLongitude(location.longitude);
                  if (location.address)
                    setPublicAddress(location.address.slice(0, 500));
                }}
              />

              {latitude !== null && longitude !== null && (
                <div className="mt-3 flex flex-wrap items-center gap-4">
                  <span className="text-sm text-emerald-700">
                    Konum seçildi: {latitude.toFixed(6)}, {longitude.toFixed(6)}
                  </span>
                  <button type="button"
                    className="text-sm font-semibold text-red-600"
                    onClick={() => {
                      setLatitude(null);
                      setLongitude(null);
                    }}>
                    Konumu temizle
                  </button>
                </div>
              )}
            </div>
          )}
        </Section>

        <Section title="6. İşletme Fotoğrafları"
          description="Kapak fotoğrafı dahil en fazla 5 fotoğraf ekleyebilirsiniz.">

          {!selectedPlan ? (
            <p className="text-sm text-slate-500">
              Önce üyelik paketi seçin.
            </p>
          ) : !selectedPlan.features.photoEnabled ? (
            <p className="text-sm text-amber-700">
              Seçilen pakette fotoğraf ekleme hakkı bulunmuyor.
            </p>
          ) : (
            <>
              <div className="grid gap-5 sm:grid-cols-2 xl:grid-cols-5">
                {photos.map((photo, index) => (
                  <div key={`${photo.name}-${index}`}
                    className="rounded-lg border border-slate-200 p-4">

                    <PhotoPreview file={photo} />

                    <p className="font-semibold text-[#102c50]">
                      {index === 0
                        ? "Kapak Fotoğrafı"
                        : `Galeri Fotoğrafı ${index}`}
                    </p>

                    <p className="mt-2 truncate text-sm text-slate-500">
                      {photo.name}
                    </p>

                    <p className="mt-1 text-xs text-slate-500">
                      {(photo.size / 1024 / 1024).toFixed(2)} MB
                    </p>

                    <div className="mt-4 flex flex-wrap gap-3">
                      {index !== 0 && (
                        <button type="button"
                          className="text-sm font-semibold text-blue-700"
                          onClick={() => setPhotos(current => [
                            current[index],
                            ...current.filter((_, i) => i !== index)
                          ])}>
                          Kapak yap
                        </button>
                      )}

                      <button type="button"
                        className="text-sm font-semibold text-red-600"
                        onClick={() => setPhotos(current =>
                          current.filter((_, i) => i !== index))}>
                        Kaldır
                      </button>
                    </div>
                  </div>
                ))}

                {photos.length < 5 && (
                  <div className="flex min-h-36 flex-col
                    items-center justify-center rounded-lg border-2
                    border-dashed border-slate-300 p-5 hover:bg-slate-50">

                    <button type="button"
                      disabled={Boolean(editingPhoto) || saving}
                      onClick={() => photoInputRef.current?.click()}
                      className="flex w-full flex-col items-center justify-center">
                      <span className="text-3xl text-slate-400">+</span>
                      <span className="mt-2 font-semibold text-[#102c50]">
                        Fotoğraf Ekle
                      </span>
                    </button>

                    <input type="file"
                      ref={photoInputRef}
                      accept="image/jpeg,image/png,image/webp"
                      className="hidden"
                      disabled={Boolean(editingPhoto) || saving}
                      onChange={e => {
                        const file = e.target.files?.[0];
                        e.target.value = "";

                        if (!file) return;

                        if (!["image/jpeg", "image/png", "image/webp"]
                          .includes(file.type)) {
                          setError("JPG, PNG veya WebP fotoğraf seçin.");
                          return;
                        }

                        if (file.size > 5 * 1024 * 1024) {
                          setError("Fotoğraf en fazla 5 MB olabilir.");
                          return;
                        }

                        setError("");
                        setEditingPhoto(file);
                      }}
                    />
                  </div>
                )}
              </div>

              <p className="mt-4 text-sm text-slate-500">
                {photos.length}/5 fotoğraf. İlk fotoğraf kapak olarak kullanılacaktır.
                Fotoğraflar 1200 × 800 piksel olarak düzenlenecektir.
              </p>
            </>
          )}
        </Section>

        {editingPhoto && (
        <BusinessPhotoEditor
          file={editingPhoto}
          onCancel={() => setEditingPhoto(null)}
          onSave={file => {
            setPhotos(current => current.length < 5
              ? [...current, file] : current);
            setEditingPhoto(null);
          }}
        />
      )}

        <Section title="7. Bildirim Tercihleri"
          description="İşletmenin bildirim almak istediği iletişim kanalları.">

          <div className="grid gap-5 sm:grid-cols-2 xl:grid-cols-4">
            {[
              ["notifyByEmail", "E-posta", true],
              ["notifyBySms", "SMS", false],
              ["notifyByWhatsapp", "WhatsApp", false],
              ["notifyByPush", "Anlık bildirim", true],
            ].map(([name, label, enabled]) => (
              <label key={String(name)}
                className="flex items-center gap-3 rounded-lg border
                  border-slate-200 p-4">
                <input type="checkbox" name={String(name)}
                  defaultChecked={Boolean(enabled)} />
                {label}
              </label>
            ))}
          </div>
        </Section>

        <Section title="8. Fatura Bilgileri"
          description="İsteğe bağlı olarak işletmenin fatura bilgilerini kaydedebilirsiniz.">

          <label className="flex items-center gap-3 font-semibold">
            <input type="checkbox" checked={billingEnabled}
              onChange={e => setBillingEnabled(e.target.checked)} />
            Fatura bilgilerini ekle
          </label>

          {billingEnabled && (
            <div className="mt-5 grid gap-5 md:grid-cols-2 xl:grid-cols-3">

              <Field label="Fatura Tipi">
                <select value={billingType}
                  onChange={e => setBillingType(e.target.value)}
                  className={inputClass}>
                  <option value="individual">Bireysel</option>
                  <option value="sole_proprietorship">Şahıs Şirketi</option>
                  <option value="corporate">Kurumsal Şirket</option>
                </select>
              </Field>

              <Field label="Ad Soyad / Ticari Unvan *">
                <input name="billingNameOrTitle"
                  {...editableField("billingNameOrTitle", billingType === "individual" ? ownerName : businessName)} required
                  maxLength={250} className={inputClass} />
              </Field>

              {billingType === "sole_proprietorship" && (
                <Field label="İşletme Sahibinin Adı Soyadı *">
                  <input name="billingFullName"
                  {...editableField("billingFullName", ownerName)} required
                    maxLength={200} className={inputClass} />
                </Field>
              )}

              {billingType !== "corporate" && (
                <Field label="T.C. Kimlik Numarası">
                  <input name="billingIdentityNumber"
                    inputMode="numeric" maxLength={11}
                    pattern="[0-9]{11}"
                    required={billingType === "individual"}
                    className={inputClass} />
                </Field>
              )}

              {billingType !== "individual" && (
                <>
                  <Field label="Vergi Kimlik Numarası">
                    <input name="billingTaxNumber"
                      inputMode="numeric" maxLength={10}
                      pattern="[0-9]{10}"
                      required={billingType === "corporate"}
                      className={inputClass} />
                  </Field>

                  <Field label="Vergi Dairesi *">
                    <input name="billingTaxOffice" required
                      maxLength={150} className={inputClass} />
                  </Field>
                </>
              )}

              <Field label="Fatura E-posta Adresi *">
                <input name="billingEmail"
                  {...editableField("billingEmail", ownerEmail)} type="email" required
                  maxLength={254} className={inputClass} />
              </Field>

              <Field label="Fatura Telefonu *">
                <input name="billingPhone"
                  {...editableField("billingPhone", ownerPhone)} type="tel" required
                  maxLength={30} className={inputClass} />
              </Field>

              <Field label="Fatura İli *">
                <input name="billingCity"
                  {...editableField("billingCity", selectedCity?.name ?? "")} required
                  maxLength={100} className={inputClass} />
              </Field>

              <Field label="Fatura İlçesi *">
                <input name="billingDistrict"
                  {...editableField("billingDistrict", selectedDistrict?.name ?? "")} required
                  maxLength={100} className={inputClass} />
              </Field>

              <div className="md:col-span-2 xl:col-span-3">
                <Field label="Fatura Adresi *">
                  <textarea name="billingAddress"
                  {...editableField("billingAddress", publicAddress)} required
                    maxLength={500} rows={3}
                    className={inputClass} />
                </Field>
              </div>
            </div>
          )}

          <p className="mt-4 text-sm text-slate-500">
            Bu bilgiler yalnızca fatura profiline kaydedilir.
            Otomatik fatura veya tahsilat oluşturulmaz.
          </p>
        </Section>

      </fieldset>

      {error && (
        <div role="alert"
          className="mt-5 rounded-lg bg-red-50 p-4 text-red-700">
          {error}
        </div>
      )}

      {createdId ? (
        <section className="mt-8 rounded-xl border border-emerald-200
          bg-emerald-50 p-6">

          <h2 className="text-2xl font-bold text-emerald-800">
            İşletme başarıyla oluşturuldu ve yayınlandı.
          </h2>

          <p className="mt-3 text-emerald-700">
            İşletme hesabı ve seçilen üyelik paketi aktifleştirildi.
          </p>

          {photos.length > 0 && (
            <div className="mt-4">
              <p className="font-semibold">
                Fotoğraf yükleme: {uploadedCount}/{photos.length}
              </p>

              <progress
                className="mt-2 h-3 w-full"
                value={uploadedCount}
                max={photos.length}
              />
            </div>
          )}

          {photoUploadError && (
            <div role="alert"
              className="mt-4 rounded-lg bg-amber-100 p-4 text-amber-900">
              {photoUploadError}
            </div>
          )}

          {saving ? (
            <p className="mt-4 font-semibold">
              Fotoğraf işlemleri devam ediyor...
            </p>
          ) : (
            <div className="mt-6 flex flex-wrap gap-4">
              <button type="button"
                onClick={() =>
                  router.push(`/admin/isletmeler/${createdId}`)}
                className="rounded-lg bg-[#102c50] px-6 py-3
                  font-semibold text-white">
                İşletmeyi Yönet
              </button>

              <button type="button"
                onClick={() => router.push("/admin/isletmeler")}
                className="rounded-lg border border-slate-300
                  bg-white px-6 py-3 font-semibold text-slate-700">
                İşletme Listesine Dön
              </button>
            </div>
          )}
        </section>
      ) : (
        <div className="flex flex-wrap items-center justify-end
          gap-4 py-8">

          <button type="button"
            disabled={saving}
            onClick={() => router.push("/admin/isletmeler")}
            className="rounded-lg border border-slate-300
              bg-white px-8 py-3 font-semibold text-slate-700
              disabled:opacity-50">
            Vazgeç
          </button>

          <button type="submit"
            disabled={saving || !selectedPlan || Boolean(editingPhoto)}
            className="rounded-lg bg-[#102c50] px-8 py-3
              text-lg font-semibold text-white
              hover:bg-[#183e6b] disabled:opacity-50">
            {saving
              ? "İşletme oluşturuluyor..."
              : "İşletmeyi Oluştur ve Yayınla"}
          </button>
        </div>
      )}

    </form>
  );
}
