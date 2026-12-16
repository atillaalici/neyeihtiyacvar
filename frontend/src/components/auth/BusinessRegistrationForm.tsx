"use client";

import dynamic from "next/dynamic";

import { FormEvent, useEffect, useMemo, useState } from "react";
import Link from "next/link";
import type { ABCSelection } from "@/components/auth/CategoryABCSelector";
import { RegistrationServiceSelector } from "@/components/auth/RegistrationServiceSelector";
import { useRouter } from "next/navigation";

import { Button } from "@/components/ui/button";
import { SearchableCatalogSelect } from "@/components/auth/SearchableCatalogSelect";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { apiBaseUrl } from "@/lib/api";
import { getStoredSiteLocation } from "@/lib/site-location";
import { getAccessToken, getStoredUser, saveAuth, type AuthResponse } from "@/lib/auth";
import type { CategoryDto } from "@/lib/categories";
import {
  getLegalDocument,
  type LegalDocumentData,
} from "@/components/legal/legal-data";

type DistrictDto = {
  id: string;
  slug: string;
  name: string;
};

type CityDto = {
  id: string;
  slug: string;
  name: string;
  districts: DistrictDto[];
};

const BusinessLocationMap = dynamic(() => import("@/components/location/BusinessLocationMap"), { ssr: false });

const BUSINESS_DRAFT_KEY = "neyeihtiyacvar.businessRegistrationDraft";

type BusinessRegistrationDraft = {
  businessName?: string;
  applicantName?: string;
  email?: string;
  phoneNumber?: string;
  citySlug?: string;
  districtSlug?: string;
  publicAddress?: string | null;
  latitude?: number | null;
  longitude?: number | null;
  categorySlug?: string;
  serviceSlug?: string;
  additionalServiceSlug?: string | null;
  additionalCategorySlug?: string | null;
  additionalServiceSelections?: Array<{ categorySlug: string; serviceSlug: string }>;
  categoryServiceIds?: string[];
  categoryLibraryWorkIds?: string[];
};
type BusinessRegisterResponse = AuthResponse & {
  applicationId: string | null;
  providerId: string | null;
  verificationRequired: boolean;
  message: string;
};

function toSlug(value: string) {
  return value
    .toLocaleLowerCase("tr-TR")
    .replaceAll("ı", "i")
    .replaceAll("ğ", "g")
    .replaceAll("ü", "u")
    .replaceAll("ş", "s")
    .replaceAll("ö", "o")
    .replaceAll("ç", "c")
    .replace(/[^a-z0-9]+/g, "-")
    .replace(/(^-|-$)/g, "");
}

function normalizePhoneDigits(value: string) {
  let digits = value.replace(/\D/g, "");

  if (digits.startsWith("90") && digits.length >= 12) {
    digits = digits.slice(2);
  }

  if (digits.startsWith("0")) {
    digits = digits.slice(1);
  }

  return digits.slice(0, 10);
}

function formatPhone(value: string) {
  const digits = normalizePhoneDigits(value);
  const p1 = digits.slice(0, 3);
  const p2 = digits.slice(3, 6);
  const p3 = digits.slice(6, 8);
  const p4 = digits.slice(8, 10);

  return [p1, p2, p3, p4].filter(Boolean).join(" ");
}

export function BusinessRegistrationForm({
  selectedPlanCode,
  onStepChange,
}: {
  selectedPlanCode?: string | null;
  onStepChange?: (step: number) => void;
}) {
  const router = useRouter();
  const [mapLatitude, setMapLatitude] = useState<number | null>(null);
  const [mapLongitude, setMapLongitude] = useState<number | null>(null);
  const [mapAddress, setMapAddress] = useState("");

  const [categories, setCategories] = useState<CategoryDto[]>([]);
  const [cities, setCities] = useState<CityDto[]>([]);
  const [catalogLoading, setCatalogLoading] = useState(true);
  const [wizardStep, setWizardStep] = useState(2);
  const membershipContinueUrl = selectedPlanCode
    ? `/uyelik/odeme?paket=${encodeURIComponent(selectedPlanCode)}`
    : "/uyelik/odeme?paket=kobi";


  const [businessName, setBusinessName] = useState("");
  const [applicantName, setApplicantName] = useState("");
  const [email, setEmail] = useState("");
  const [phoneNumber, setPhoneNumber] = useState("");
  const [citySlug, setCitySlug] = useState("");
  const [districtSlug, setDistrictSlug] = useState("");
  const [categorySlug, setCategorySlug] = useState("");
  const [serviceSlug, setServiceSlug] = useState("");
  const [additionalCategorySlug, setAdditionalCategorySlug] = useState("");
  const [additionalServiceSlug, setAdditionalServiceSlug] = useState("");
  const [abcSelection, setAbcSelection] = useState<ABCSelection>({
    categoryServiceIds: [],
    categoryLibraryWorkIds: [],
  });
  const [extraServices, setExtraServices] = useState<
    Array<{ categorySlug: string; serviceSlug: string }>
  >([]);
  const [password, setPassword] = useState("");
  const [passwordAgain, setPasswordAgain] = useState("");
  const [showPassword, setShowPassword] = useState(false);
  const [showPasswordAgain, setShowPasswordAgain] = useState(false);
  const [termsAccepted, setTermsAccepted] = useState(false);
  const [legalModalDocument, setLegalModalDocument] =
    useState<LegalDocumentData | null>(null);
  const [existingAccountMode, setExistingAccountMode] =
    useState(false);

  useEffect(() => {
    const timer = window.setTimeout(() => {
      setExistingAccountMode(
        Boolean(getStoredUser() && getAccessToken()),
      );
    }, 0);

    return () => {
      window.clearTimeout(timer);
    };
  }, []);
  useEffect(() => {
    const existingUser = getStoredUser();
    const siteLocation = getStoredSiteLocation();

    let draft: BusinessRegistrationDraft | null = null;

    const rawDraft =
      sessionStorage.getItem(BUSINESS_DRAFT_KEY) ??
      localStorage.getItem(BUSINESS_DRAFT_KEY);

    if (rawDraft) {
      try {
        draft = JSON.parse(rawDraft) as BusinessRegistrationDraft;
      } catch {
        sessionStorage.removeItem(BUSINESS_DRAFT_KEY);
        localStorage.removeItem(BUSINESS_DRAFT_KEY);
      }
    }

    const timer = window.setTimeout(() => {
      setBusinessName((current) =>
        current || draft?.businessName?.trim() || "",
      );

      setApplicantName((current) =>
        current ||
        draft?.applicantName?.trim() ||
        existingUser?.displayName?.trim() ||
        "",
      );

      setEmail((current) =>
        current ||
        draft?.email?.trim() ||
        existingUser?.email?.trim() ||
        "",
      );

      setPhoneNumber((current) =>
        current ||
        draft?.phoneNumber?.trim() ||
        existingUser?.phoneNumber?.trim() ||
        "",
      );

      const preferredCity =
        draft?.citySlug?.trim() ||
        existingUser?.citySlug?.trim() ||
        siteLocation?.citySlug ||
        "";

      const preferredDistrict =
        draft?.citySlug?.trim()
          ? draft?.districtSlug?.trim() || ""
          : existingUser?.citySlug?.trim()
            ? existingUser?.districtSlug?.trim() || ""
            : siteLocation?.districtSlug || "";

      setCitySlug((current) => current || preferredCity);
      setDistrictSlug((current) => current || preferredDistrict);

      setMapAddress((current) =>
        current || draft?.publicAddress?.trim() || "",
      );

      setMapLatitude((current) =>
        current ?? draft?.latitude ?? null,
      );

      setMapLongitude((current) =>
        current ?? draft?.longitude ?? null,
      );

      setCategorySlug((current) =>
        current || draft?.categorySlug?.trim() || "",
      );

      setServiceSlug((current) =>
        current || draft?.serviceSlug?.trim() || "",
      );

      setAdditionalServiceSlug((current) =>
        current ||
        draft?.additionalServiceSlug?.trim() ||
        "",
      );

      const savedAdditionalSelections =
        draft?.additionalServiceSelections ?? [];
      const firstSavedAdditional = savedAdditionalSelections[0];

      setAdditionalCategorySlug((current) =>
        current ||
        draft?.additionalCategorySlug?.trim() ||
        firstSavedAdditional?.categorySlug?.trim() ||
        "",
      );
      setAdditionalServiceSlug((current) =>
        current ||
        draft?.additionalServiceSlug?.trim() ||
        firstSavedAdditional?.serviceSlug?.trim() ||
        "",
      );
      setAbcSelection((current) =>
        current.categoryServiceIds.length || current.categoryLibraryWorkIds.length
          ? current
          : {
              categoryServiceIds: draft?.categoryServiceIds ?? [],
              categoryLibraryWorkIds: draft?.categoryLibraryWorkIds ?? [],
            },
      );
      setExtraServices((current) =>
        current.length > 0
          ? current
          : savedAdditionalSelections.slice(1),
      );
    }, 0);

    return () => {
      window.clearTimeout(timer);
    };
  }, []);
  const [businessTermsAccepted, setBusinessTermsAccepted] = useState(false);

  const [submitting, setSubmitting] = useState(false);
  const [verifyWorking, setVerifyWorking] = useState(false);
  const [error, setError] = useState("");
  const [registered, setRegistered] =
    useState<BusinessRegisterResponse | null>(null);
  useEffect(() => {
    onStepChange?.(registered ? 3 : wizardStep - 1);
  }, [onStepChange, registered, wizardStep]);
  const effectivePlanCode = selectedPlanCode || "kobi";

  const [planCapacity, setPlanCapacity] = useState<{
    code: string;
    serviceLimit: number;
    workLimit: number | null;
  } | null>(null);

  const [planLoading, setPlanLoading] = useState(true);
  const [planError, setPlanError] = useState("");

  const [previousPlanCode, setPreviousPlanCode] =
    useState(effectivePlanCode);

  if (previousPlanCode !== effectivePlanCode) {
    setPreviousPlanCode(effectivePlanCode);
    setPlanLoading(true);
    setPlanError("");
    setPlanCapacity(null);
  }

  useEffect(() => {
    const controller = new AbortController();

    async function loadPlan() {
      try {
        const response = await fetch(
          `${apiBaseUrl}/api/membership-plans`,
          { cache: "no-store", signal: controller.signal }
        );

        if (!response.ok) throw new Error();

        const data = await response.json();

        if (!Array.isArray(data)) throw new Error();

        const plan = data.find(item => item.code === effectivePlanCode);

        if (
          !plan ||
          !Number.isInteger(plan.serviceLimit) ||
          plan.serviceLimit < 1 ||
          (plan.workLimit !== null &&
            (!Number.isInteger(plan.workLimit) || plan.workLimit < 1))
        ) {
          throw new Error();
        }

        if (!controller.signal.aborted) {
          setPlanCapacity({
            code: plan.code,
            serviceLimit: plan.serviceLimit,
            workLimit: plan.workLimit
          });
        }
      } catch {
        if (!controller.signal.aborted) {
          setPlanError("Seçilen paketin güncel hizmet kapasitesi alınamadı.");
        }
      } finally {
        if (!controller.signal.aborted) {
          setPlanLoading(false);
        }
      }
    }

    void loadPlan();

    return () => controller.abort();
  }, [effectivePlanCode]);

  const planReady =
    !planLoading &&
    !planError &&
    planCapacity?.code === effectivePlanCode;

  const planServiceLimit = planReady
    ? planCapacity!.serviceLimit
    : 0;

  const additionalServiceLimit = Math.max(0, planServiceLimit - 1);

  const allAdditionalSelections = [
    {
      categorySlug: additionalCategorySlug,
      serviceSlug: additionalServiceSlug,
    },
    ...extraServices,
  ].slice(0, additionalServiceLimit);

  function setAdditionalSelection(
    slotIndex: number,
    patch: Partial<{
      categorySlug: string;
      serviceSlug: string;
    }>,
  ) {
    if (slotIndex === 0) {
      if (patch.categorySlug !== undefined) {
        setAdditionalCategorySlug(patch.categorySlug);
      }

      if (patch.serviceSlug !== undefined) {
        setAdditionalServiceSlug(patch.serviceSlug);
      }

      return;
    }

    const extraIndex = slotIndex - 1;

    setExtraServices((current) => {
      const next = [...current];

      while (next.length <= extraIndex) {
        next.push({
          categorySlug: "",
          serviceSlug: "",
        });
      }

      next[extraIndex] = {
        ...next[extraIndex],
        ...patch,
      };

      return next;
    });
  }

  function clearAdditionalSelection(slotIndex: number) {
    setAdditionalSelection(slotIndex, {
      categorySlug: "",
      serviceSlug: "",
    });
  }
  const selectedCategory = useMemo(
    () => categories.find((item) => item.slug === categorySlug) ?? null,
    [categories, categorySlug],
  );

  function normalizeLocationName(value: string) {
    return value
      .toLocaleLowerCase("tr-TR")
      .normalize("NFD")
      .replace(/[\u0300-\u036f]/g, "")
      .replace(/\b(ili|ilcesi|ilçesi)\b/g, "")
      .replace(/[^a-z0-9çğıöşü]/g, "");
  }

  function applyMapAdministrativeArea(
    cityName?: string,
    districtName?: string,
    districtCandidates: string[] = [],
  ) {
    if (!cityName) return;

    const wantedCity = normalizeLocationName(cityName);
    const matchedCity = cities.find((city) => {
      const name = normalizeLocationName(city.name);
      return (
        name === wantedCity ||
        wantedCity.includes(name) ||
        name.includes(wantedCity)
      );
    });

    if (!matchedCity) return;
    setCitySlug(matchedCity.slug);

    const rawCandidates = [
      districtName,
      ...districtCandidates,
    ].filter((value): value is string => Boolean(value));

    const candidates = Array.from(
      new Set(rawCandidates.map((value) => normalizeLocationName(value))),
    ).filter(Boolean);

    const matchedDistrict = matchedCity.districts.find((district) => {
      const districtKey = normalizeLocationName(district.name);
      return candidates.some(
        (candidate) =>
          candidate === districtKey ||
          candidate.startsWith(districtKey) ||
          candidate.endsWith(districtKey),
      );
    });

    // Buyuksehir olmayan illerde Nominatim merkez ilceyi bazen il adi,
    // sehir veya belediye olarak dondurur. Katalogda "Merkez" varsa ve
    // idari adaylardan biri il adina esitse Merkez'i sec.
    const centerDistrict =
      matchedDistrict ??
      matchedCity.districts.find(
        (district) => normalizeLocationName(district.name) === "merkez",
      );

    const cityAppearsAsDistrict = candidates.some(
      (candidate) => candidate === normalizeLocationName(matchedCity.name),
    );

    if (matchedDistrict) {
      setDistrictSlug(matchedDistrict.slug);
    } else if (centerDistrict && cityAppearsAsDistrict) {
      setDistrictSlug(centerDistrict.slug);
    } else {
      setDistrictSlug("");
    }
  }
  const selectedCity = useMemo(
    () => cities.find((item) => item.slug === citySlug) ?? null,
    [cities, citySlug],
  );

  const serviceOptions = selectedCategory?.services ?? [];
  const selectedAdditionalCategory = useMemo(
    () =>
      categories.find(
        (category) => category.slug === additionalCategorySlug,
      ) ?? null,
    [categories, additionalCategorySlug],
  );

  const additionalServiceOptions =
    selectedAdditionalCategory?.services ?? [];
  const districtOptions = selectedCity?.districts ?? [];

  useEffect(() => {
    let active = true;

    (async () => {
      try {
        const [categoryResponse, locationResponse] = await Promise.all([
          fetch(`${apiBaseUrl}/api/categories`, { cache: "no-store" }),
          fetch(`${apiBaseUrl}/api/locations`, { cache: "no-store" }),
        ]);

        if (!categoryResponse.ok || !locationResponse.ok) {
          throw new Error();
        }

        const [categoryData, locationData] = await Promise.all([
          categoryResponse.json(),
          locationResponse.json(),
        ]);

        if (active) {
          setCategories(categoryData);
          setCities(locationData);
        }
      } catch {
        if (active) {
          setError("Kategori ve konum bilgileri yüklenemedi.");
        }
      } finally {
        if (active) {
          setCatalogLoading(false);
        }
      }
    })();

    return () => {
      active = false;
    };
  }, []);

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setError("");

    if (!planReady) {
      setError("Güncel paket bilgileri doğrulanamadı.");
      return;
    }

    if (abcSelection.categoryServiceIds.length > planServiceLimit) {
      setError("Seçilen hizmet grubu sayısı paket hakkınızı aşıyor.");
      return;
    }

    if (typeof window !== "undefined") {
      if (selectedPlanCode) {
        sessionStorage.setItem(
          "neyeihtiyacvar.selectedPlanCode",
          selectedPlanCode,
        );
      } else {
        sessionStorage.removeItem(
          "neyeihtiyacvar.selectedPlanCode",
        );
      }
    }

    const phoneDigits =
      normalizePhoneDigits(phoneNumber);

    if (
      !businessName.trim() ||
      !applicantName.trim() ||
      !email.trim() ||
      phoneDigits.length !== 10 ||
      !phoneDigits.startsWith("5") ||
      !citySlug ||
      !districtSlug ||
      !businessTermsAccepted ||
      !termsAccepted ||
      (!existingAccountMode &&
        (!password || !passwordAgain))
    ) {
      setError(
        "Lütfen zorunlu alanların tamamını doğru şekilde doldur.",
      );
      return;
    }

    if (!existingAccountMode) {
      if (password !== passwordAgain) {
        setError(
          "Şifreler birbiriyle aynı olmalıdır.",
        );
        return;
      }

      if (
        password.length < 6
      ) {
        setError(
          "Şifre en az 6 karakter olmalıdır.",
        );
        return;
      }
    }

    if (
      additionalCategorySlug === categorySlug &&
      additionalServiceSlug &&
      additionalServiceSlug === serviceSlug
    ) {
      setError(
        "Ek hizmet, ana hizmet ile aynı olamaz.",
      );
      return;
    }

    setSubmitting(true);

    try {
      const accessToken =
        existingAccountMode
          ? getAccessToken()
          : null;

      const response = await fetch(
        `${apiBaseUrl}/api/provider-applications/register`,
        {
          method: "POST",
          headers: {
            "Content-Type": "application/json",
            ...(accessToken
              ? {
                  Authorization:
                    `Bearer ${accessToken}`,
                }
              : {}),
          },
          body: JSON.stringify({
            businessName: businessName.trim(),
            applicantName:
              applicantName.trim(),
            email: email.trim(),
            phoneNumber:
              `+90${phoneDigits}`,
            citySlug,
            districtSlug,
            publicAddress: mapAddress.trim() || null,
            latitude: mapLatitude,
            longitude: mapLongitude,
            categorySlug,
            serviceSlug,
            additionalCategorySlug:
              additionalCategorySlug || null,
            additionalServiceSlug:
              additionalServiceSlug || null,
            categoryServiceIds: abcSelection.categoryServiceIds,
            categoryLibraryWorkIds: abcSelection.categoryLibraryWorkIds,
            planCode: selectedPlanCode,
            password:
              existingAccountMode
                ? null
                : password,
          }),
        },
      );

      const data = await response.json();

      if (!response.ok) {
        const firstError =
          data?.errors &&
          Object.values(data.errors)
            .flat()
            .find(Boolean);

        setError(
          (typeof firstError === "string"
            ? firstError
            : null) ??
            data?.message ??
            "İşletme kaydı oluşturulamadı.",
        );
        return;
      }

      const registerData =
        data as BusinessRegisterResponse;

      saveAuth(registerData);

      const businessDraft =
        JSON.stringify({
          providerKind: "esnaf",
          businessName: businessName.trim(),
          applicantName:
            applicantName.trim(),
          email: email.trim(),
          phoneNumber:
            `+90${phoneDigits}`,
          citySlug,
          districtSlug,
          publicAddress: mapAddress.trim() || null,
          latitude: mapLatitude,
          longitude: mapLongitude,
          categorySlug,
          serviceSlug,
          categoryServiceIds: abcSelection.categoryServiceIds,
          categoryLibraryWorkIds: abcSelection.categoryLibraryWorkIds,
          additionalServiceSelections:
            allAdditionalSelections
              .filter(
                (item) =>
                  item.categorySlug &&
                  item.serviceSlug,
              )
              .map((item) => ({
                categorySlug:
                  item.categorySlug,
                serviceSlug:
                  item.serviceSlug,
              })),
          additionalServices:
            allAdditionalSelections
              .map(
                (item) =>
                  item.serviceSlug,
              )
              .filter(Boolean),
          additionalCategorySlug:
            additionalCategorySlug || null,
          additionalServiceSlug:
            additionalServiceSlug || null,
          selectedPlanCode:
            selectedPlanCode ?? null,
          userId:
            registerData.user.id,
        });

      sessionStorage.setItem(
        BUSINESS_DRAFT_KEY,
        businessDraft,
      );

      localStorage.setItem(
        BUSINESS_DRAFT_KEY,
        businessDraft,
      );

      if (selectedPlanCode) {
        sessionStorage.setItem(
          "neyeihtiyacvar.selectedPlanCode",
          selectedPlanCode,
        );
      }

      /*
       * Mevcut ve zaten dogrulanmis kullanici icin
       * tekrar dogrulama ekrani gostermiyoruz.
       */
      if (
        existingAccountMode &&
        !registerData.verificationRequired
      ) {
        window.location.assign(
          membershipContinueUrl,
        );
        return;
      }

      if (registerData.verificationRequired) {
        const params = new URLSearchParams({
          userId: registerData.user.id,
          email: registerData.user.email,
          channel: "email",
          autoSend: "1",
          returnUrl: membershipContinueUrl,
        });

        router.push(`/dogrula?${params.toString()}`);
        return;
      }

      setRegistered(registerData);
    } catch {
      setError(
        "Sunucuya bağlanılamadı. Backend bağlantısını kontrol et.",
      );
    } finally {
      setSubmitting(false);
    }
  }
  async function verifyNow(channel: "email" | "phone") {
    if (!registered || verifyWorking) {
      return;
    }

    if (channel === "phone" && !registered.user.phoneNumber) {
      setError("Hesabınızda doğrulanacak telefon numarası bulunmuyor.");
      return;
    }

    setVerifyWorking(true);
    setError("");

    try {
      const response = await fetch(
        `${apiBaseUrl}/api/auth/verification/resend`,
        {
          method: "POST",
          headers: {
            "Content-Type": "application/json",
          },
          body: JSON.stringify({
            userId: registered.user.id,
            channel,
          }),
        },
      );

      const data = await response.json();

      if (!response.ok) {
        setError(
          data?.message ??
            (channel === "email"
              ? "E-posta doğrulama kodu gönderilemedi."
              : "Telefon doğrulama kodu gönderilemedi."),
        );
        return;
      }

      const params = new URLSearchParams({
        userId: registered.user.id,
        email: registered.user.email,
        phone: registered.user.phoneNumber ?? "",
        channel,
        returnUrl: membershipContinueUrl,
      });

      router.push(`/dogrula?${params.toString()}`);
    } catch {
      setError(
        channel === "email"
          ? "Doğrulama e-postası gönderilirken sunucuya bağlanılamadı."
          : "Doğrulama kodu gönderilirken sunucuya bağlanılamadı.",
      );
    } finally {
      setVerifyWorking(false);
    }
  }

  if (registered) {
    return (
      <div className="mt-4">
        <div className="text-center">
          <h2 className="font-display text-3xl font-bold sm:text-4xl">
            Hesap Doğrulama
          </h2>
          <p className="mt-2 text-sm text-muted-foreground sm:text-base">
            İşletmenizin yayına alınabilmesi için e-posta adresinizi doğrulayın.
          </p>
        </div>

        {error ? (
          <div className="mx-auto mt-4 max-w-3xl rounded-xl border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">
            {error}
          </div>
        ) : null}

        <div className="mx-auto mt-6 max-w-lg">
          <div className="rounded-[22px] border border-border bg-card p-5 shadow-sm">
            <div className="grid size-12 place-items-center rounded-full bg-orange-100 text-orange-600">
              <span className="text-2xl" aria-hidden="true">✉</span>
            </div>
            <h3 className="mt-4 font-display text-xl font-bold">
              E-posta Doğrulaması
            </h3>
            <p className="mt-2 min-h-12 text-sm leading-6 text-muted-foreground">
              Kayıt sırasında belirttiğiniz e-posta adresine doğrulama kodu göndereceğiz.
            </p>
            <div className="mt-4 rounded-xl border border-input bg-background px-4 py-3 text-sm font-medium">
              {registered.user.email}
            </div>
            <button type="button"
              className="mt-3 text-sm font-semibold text-primary underline"
              onClick={() => {
                const params = new URLSearchParams({
                  userId: registered.user.id,
                  email: registered.user.email,
                  channel: "email",
                  returnUrl: membershipContinueUrl,
                });
                router.push(`/dogrula?${params.toString()}`);
              }}>
              E-posta Adresimi Değiştir
            </button>
            <Button
              type="button"
              className="mt-4 w-full"
              size="lg"
              onClick={() => void verifyNow("email")}
              disabled={verifyWorking}
            >
              {verifyWorking ? "Kod gönderiliyor..." : "E-posta ile Doğrula"}
            </Button>
          </div>


        </div>


        <div className="mx-auto mt-5 flex max-w-4xl items-center justify-between">
          <button
            type="button"
            onClick={() => router.back()}
            className="rounded-xl border border-border px-4 py-2 text-sm font-semibold transition hover:bg-muted"
          >
            Geri
          </button>
          <p className="max-w-md text-right text-sm font-medium text-muted-foreground">
            Ödeme adımına geçebilmek için e-posta adresinizi doğrulamanız zorunludur.
          </p>
        </div>
      </div>
    );
  }

  if (wizardStep === 2) {

    function goNextFromStep2() {
      const phoneDigits = phoneNumber
        .replace(/\D/g, "")
        .replace(/^90/, "")
        .replace(/^0/, "")
        .slice(-10);

      if (
        !applicantName.trim() ||
        !email.trim() ||
        phoneDigits.length !== 10 ||
        !phoneDigits.startsWith("5") ||
        !businessName.trim() ||
        !termsAccepted ||
        !businessTermsAccepted
      ) {
        setError("Lütfen zorunlu alanları eksiksiz ve doğru şekilde doldurun ve sözleşmeleri onaylayın.");
        return;
      }

      if (!existingAccountMode) {
        if (!password || !passwordAgain) {
          setError("Lütfen şifrenizi ve şifre tekrarını girin.");
          return;
        }

        if (password !== passwordAgain) {
          setError("Şifreler birbiriyle eşleşmiyor.");
          return;
        }

        if (
          password.length < 6
        ) {
          setError(
            "Şifre en az 6 karakter olmalıdır.",
          );
          return;
        }
      }

      setError("");
      setWizardStep(3);
    }

    return (
      <div className="mt-3">
        <div className="rounded-[22px] border border-border bg-card p-4 shadow-sm">
        <div className="flex items-start justify-between gap-3">
          <div>
            <h2 className="mt-0.5 font-display text-xl font-bold">
              İşletme bilgileri
            </h2>
            <p className="mt-0.5 text-[13px] leading-5 text-muted-foreground">
              İşletmenizi ve yetkili kişiyi tanımlayan temel bilgileri girin.
            </p>
          </div>

        </div>

        <div className="mt-3 grid gap-x-3 gap-y-2.5 sm:grid-cols-2">
          {
            <div className="sm:col-span-2">
              <label className="mb-1 block text-[13px] font-medium">
                İşletme Adı *
              </label>
              <input
                value={businessName}
                onChange={(event) => setBusinessName(event.target.value)}
                maxLength={200}
                className="h-10 w-full rounded-xl border border-input bg-background px-3 text-sm outline-none transition focus:ring-2 focus:ring-primary/15"
                placeholder="İşletme adını yazın"
              />
            </div>
          }

          <div>
            <label className="mb-1 block text-[13px] font-medium">
              Yetkili Kişi Adı Soyadı *
            </label>
            <input
              value={applicantName}
              onChange={(event) => setApplicantName(event.target.value)}
              maxLength={150}
              className="h-10 w-full rounded-xl border border-input bg-background px-3 text-sm outline-none transition focus:ring-2 focus:ring-primary/15"
              placeholder="Yetkili kişinin adı soyadı"
            />
          </div>

          <div>
            <label className="mb-1 block text-[13px] font-medium">E-posta *</label>
            <input
              type="email"
              value={email}
              onChange={(event) => setEmail(event.target.value)}
              className="h-10 w-full rounded-xl border border-input bg-background px-3 text-sm outline-none transition focus:ring-2 focus:ring-primary/15"
              placeholder="ornek@eposta.com"
            />
          </div>

          <div className="sm:col-span-2">
            <label className="mb-1 block text-[13px] font-medium">Telefon *</label>
            <div className="flex">
              <div className="grid h-10 w-14 shrink-0 place-items-center rounded-l-xl border border-r-0 border-input bg-muted/40 text-sm">
                +90
              </div>
              <input
                inputMode="numeric"
                value={phoneNumber}
                onChange={(event) => setPhoneNumber(event.target.value)}
                className="h-10 w-full rounded-r-xl border border-input bg-background px-3 text-sm outline-none transition focus:ring-2 focus:ring-primary/15"
                placeholder="5XX XXX XX XX"
              />
            </div>
          </div>

          {!existingAccountMode ? (
            <>
              <div>
                <label className="mb-1 block text-[13px] font-medium">
                  Şifre *
                </label>
                <div className="relative">
                  <input
                    type={showPassword ? "text" : "password"}
                    value={password}
                    onChange={(event) => setPassword(event.target.value)}
                    autoComplete="new-password"
                    className="h-10 w-full rounded-xl border border-input bg-background px-3 pr-16 text-sm outline-none transition focus:ring-2 focus:ring-primary/15"
                    placeholder="En az 6 karakter"
                  />
                  <button
                    type="button"
                    onClick={() => setShowPassword((current) => !current)}
                    className="absolute inset-y-0 right-0 px-3 text-xs font-semibold text-muted-foreground hover:text-foreground"
                  >
                    {showPassword ? "Gizle" : "Göster"}
                  </button>
                </div>
              </div>

              <div>
                <label className="mb-1 block text-[13px] font-medium">
                  Şifre Tekrarı *
                </label>
                <div className="relative">
                  <input
                    type={showPasswordAgain ? "text" : "password"}
                    value={passwordAgain}
                    onChange={(event) => setPasswordAgain(event.target.value)}
                    autoComplete="new-password"
                    className="h-10 w-full rounded-xl border border-input bg-background px-3 pr-16 text-sm outline-none transition focus:ring-2 focus:ring-primary/15"
                    placeholder="Şifrenizi tekrar yazın"
                  />
                  <button
                    type="button"
                    onClick={() => setShowPasswordAgain((current) => !current)}
                    className="absolute inset-y-0 right-0 px-3 text-xs font-semibold text-muted-foreground hover:text-foreground"
                  >
                    {showPasswordAgain ? "Gizle" : "Göster"}
                  </button>
                </div>
              </div>

              <p className="sm:col-span-2 -mt-1 text-xs leading-5 text-muted-foreground">
                Şifre en az 6 karakter olmalıdır.
              </p>
            </>
          ) : null}
        </div>

        {error ? (
          <div className="mt-2.5 rounded-xl border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-700">
            {error}
          </div>
        ) : null}

                  <section
            data-location-registration-map
            className="mb-5 overflow-hidden rounded-2xl border border-orange-100 bg-white shadow-sm"
          >
            <div className="space-y-4 p-4 sm:p-5">
              <div className="grid gap-4 sm:grid-cols-2">
                <label className="block">
                  <span className="mb-2 block text-sm font-semibold text-slate-800">
                    İl <span className="text-orange-600">*</span>
                  </span>
                  <select
                    value={citySlug}
                    onChange={(event) => {
                      setCitySlug(event.target.value);
                      setDistrictSlug("");
                    }}
                    className="h-11 w-full rounded-xl border border-slate-200 bg-white px-3 text-sm outline-none transition focus:border-orange-400 focus:ring-2 focus:ring-orange-100"
                  >
                    <option value="">İl seçin</option>
                    {cities.map((city) => (
                      <option key={city.slug} value={city.slug}>
                        {city.name}
                      </option>
                    ))}
                  </select>
                </label>

                <label className="block">
                  <span className="mb-2 block text-sm font-semibold text-slate-800">
                    İlçe <span className="text-orange-600">*</span>
                  </span>
                  <select
                    value={districtSlug}
                    onChange={(event) => setDistrictSlug(event.target.value)}
                    disabled={!citySlug}
                    className="h-11 w-full rounded-xl border border-slate-200 bg-white px-3 text-sm outline-none transition disabled:cursor-not-allowed disabled:bg-slate-50 disabled:text-slate-400 focus:border-orange-400 focus:ring-2 focus:ring-orange-100"
                  >
                    <option value="">İlçe seçin</option>
                    {districtOptions.map((district) => (
                      <option key={district.slug} value={district.slug}>
                        {district.name}
                      </option>
                    ))}
                  </select>
                </label>
              </div>

            </div>
          </section>
<div className="mt-4 space-y-3 rounded-xl border border-border bg-muted/20 p-3">
          <label className="flex cursor-pointer items-start gap-3 text-[13px] leading-5">
            <input
              type="checkbox"
              checked={termsAccepted}
              onChange={(event) => setTermsAccepted(event.target.checked)}
              className="mt-0.5 size-4 shrink-0 accent-primary"
            />
            <span>
              <button
                type="button"
                onClick={(event) => {
                  event.preventDefault();
                  setLegalModalDocument(
                    getLegalDocument("kullanim-kosullari") ?? null,
                  );
                }}
                className="font-semibold text-primary underline-offset-4 hover:underline"
              >
                Kullanım ve Üyelik Koşulları
              </button>{" "}
              metnini okudum ve kabul ediyorum. *
            </span>
          </label>

          <label className="flex cursor-pointer items-start gap-3 text-[13px] leading-5">
            <input
              type="checkbox"
              checked={businessTermsAccepted}
              onChange={(event) => setBusinessTermsAccepted(event.target.checked)}
              className="mt-0.5 size-4 shrink-0 accent-primary"
            />
            <span>
              <button
                type="button"
                onClick={(event) => {
                  event.preventDefault();
                  setLegalModalDocument(
                    getLegalDocument("isletme-kosullari") ?? null,
                  );
                }}
                className="font-semibold text-primary underline-offset-4 hover:underline"
              >
                İşletme ve Hizmet Sağlayıcı Koşulları
              </button>{" "}
              metnini okudum ve kabul ediyorum. *
            </span>
          </label>
        </div>

        <div className="mt-3 flex items-center justify-between gap-3 border-t border-border pt-3">


          <button
            type="button"
            onClick={goNextFromStep2}
            className="rounded-xl bg-orange-600 px-5 py-2 text-sm font-bold text-white transition hover:bg-orange-700"
          >
            Devam Et
          </button>
        </div>
        </div>
      </div>
    );
  }
  const inputClass =
    "h-11 w-full rounded-xl border border-input bg-background px-3 text-sm outline-none transition focus:ring-2 focus:ring-primary/15";
  if (wizardStep === 3) {
    const goNextFromStep3 = () => {
      if (!planReady) {
        setError("Güncel paket bilgileri doğrulanamadı.");
        return;
      }

      if (!citySlug || !districtSlug) {
        setError("İl ve ilçe alanlarını seçin.");
        return;
      }

if (abcSelection.categoryServiceIds.length > planServiceLimit) {
        setError("Seçilen hizmet grubu sayısı paket hakkınızı aşıyor.");
        return;
      }

      setError("");
      document.getElementById("business-registration-submit")?.click();
    };

    return (
      <div className="mt-3">
        <form
          onSubmit={handleSubmit}
          className="rounded-[22px] border border-border bg-card p-4 shadow-sm"
        >
          <button
            id="business-registration-submit"
            type="submit"
            className="hidden"
            tabIndex={-1}
            aria-hidden="true"
          />
        <div>
          <h2 className="mt-0.5 font-display text-xl font-bold">
            Hizmet bilgileri
          </h2>
          <p className="mt-0.5 text-[13px] leading-5 text-muted-foreground">
            Hizmet verdiğiniz bölgeyi ve hizmet alanınızı seçin.
          </p>
        </div>

        <div className="mt-3 grid gap-x-3 gap-y-3 sm:grid-cols-2">
          <div>
            <label className="mb-1 block text-[13px] font-medium">İl *</label>
            <Select
              value={citySlug}
              onValueChange={(value) => {
                setCitySlug(value);
                setDistrictSlug("");
              }}
              disabled={catalogLoading}
            >
              <SelectTrigger className="h-10">
                <SelectValue placeholder="İl seç" />
              </SelectTrigger>
              <SelectContent>
                {cities.map((city) => (
                  <SelectItem key={city.id} value={city.slug}>
                    {city.name}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
          </div>

          <div>
            <label className="mb-1 block text-[13px] font-medium">İlçe *</label>
            <Select
              value={districtSlug}
              onValueChange={setDistrictSlug}
              disabled={!citySlug || catalogLoading}
            >
              <SelectTrigger className="h-10">
                <SelectValue placeholder="İlçe seç" />
              </SelectTrigger>
              <SelectContent>
                {districtOptions.map((district) => (
                  <SelectItem key={district.id} value={district.slug}>
                    {district.name}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
          </div>

        </div>

        <div className="mt-4 rounded-2xl border border-orange-200 bg-white p-4">
          <h3 className="text-base font-bold">
            Verdiğiniz hizmetler
          </h3>
          <p className="mt-1 mb-4 text-sm text-slate-600">
            Hizmet gruplarınızı ve bu gruplarda yaptığınız işleri seçin.
          </p>
          {planReady ? (
          <RegistrationServiceSelector
            value={abcSelection}
            onChange={setAbcSelection}
            serviceLimit={planServiceLimit}
            workLimit={planCapacity!.workLimit}
          />
          ) : (
            <p role="status" className="text-sm text-slate-600">
              {planLoading
                ? "Paket hizmet kapasitesi yükleniyor..."
                : planError || "Paket bilgileri doğrulanamadı."}
            </p>
          )}
        </div>

        {error ? (
          <div className="mt-2.5 rounded-xl border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-700">
            {error}
          </div>
        ) : null}

        <div className="mt-3 flex items-center justify-between gap-2 border-t border-border pt-3">
          <button
            type="button"
            onClick={() => {
              setError("");
              setWizardStep(2);
            }}
            className="rounded-xl border border-border px-4 py-2 text-sm font-semibold transition hover:bg-muted"
          >
            Geri
          </button>

          <button
            type="button"
            onClick={goNextFromStep3}
            className="rounded-xl bg-orange-600 px-5 py-2 text-sm font-bold text-white transition hover:bg-orange-700"
          >
            İleri
          </button>
        </div>
        </form>
      </div>
    );
  }


  return (
    <form
      onSubmit={handleSubmit}
      className="mt-5 rounded-2xl border border-border bg-card p-5 shadow-soft sm:p-7"
    >

      <div className="mb-6">
        <p className="text-sm font-semibold text-primary">
          İşletme bilgileri
        </p>
        <h2 className="mt-1 font-display text-xl font-bold">
          İşletme hesabını oluştur
        </h2>
        <p className="mt-2 text-sm leading-6 text-muted-foreground">
          İşletme hesabı ve işletme başvurusu aynı anda oluşturulur.
        </p>
      </div>

      <div className="grid gap-5 sm:grid-cols-2">
        <div className="sm:col-span-2">
          <label className="mb-2 block text-sm font-medium">
            İşletme Adı *
          </label>
          <input
            className={inputClass}
            value={businessName}
            onChange={(event) =>
              setBusinessName(event.target.value)
            }
            maxLength={200}
          />
        </div>

        <div>
          <label className="mb-2 block text-sm font-medium">
            Yetkili Kişi Adı Soyadı *
          </label>
          <input
            className={inputClass}
            value={applicantName}
            onChange={(event) =>
              setApplicantName(event.target.value)
            }
            maxLength={150}
          />
        </div>

        <div>
          <label className="mb-2 block text-sm font-medium">
            E-posta *
          </label>
          <input
            type="email"
            className={inputClass}
            value={email}
            onChange={(event) => setEmail(event.target.value)}
            maxLength={254}
          />
        </div>

        <div>
          <label className="mb-2 block text-sm font-medium">
            Telefon *
          </label>
          <div className="flex">
            <span className="flex h-11 items-center rounded-l-xl border border-r-0 border-input bg-muted px-3 text-sm">
              +90
            </span>
            <input
              inputMode="numeric"
              className={`${inputClass} rounded-l-none`}
              value={formatPhone(phoneNumber)}
              onChange={(event) =>
                setPhoneNumber(event.target.value)
              }
              placeholder="5XX XXX XX XX"
            />
          </div>
        </div>

        <div>
          <label className="mb-2 block text-sm font-medium">
            İl *
          </label>
          <Select
            value={citySlug}
            onValueChange={(value) => {
              setCitySlug(value);
              setDistrictSlug("");
            }}
            disabled={catalogLoading}
          >
            <SelectTrigger className="h-11 w-full rounded-xl">
              <SelectValue placeholder="İl seç" />
            </SelectTrigger>
            <SelectContent>
              {cities.map((city) => (
                <SelectItem key={city.id} value={city.slug}>
                  {city.name}
                </SelectItem>
              ))}
            </SelectContent>
          </Select>
        </div>

        <div>
          <label className="mb-2 block text-sm font-medium">
            İlçe *
          </label>
          <Select
            value={districtSlug}
            onValueChange={setDistrictSlug}
            disabled={!selectedCity}
          >
            <SelectTrigger className="h-11 w-full rounded-xl">
              <SelectValue placeholder="İlçe seç" />
            </SelectTrigger>
            <SelectContent>
              {districtOptions.map((district) => (
                <SelectItem
                  key={district.id}
                  value={district.slug}
                >
                  {district.name}
                </SelectItem>
              ))}
            </SelectContent>
          </Select>
        </div>

        <div>
  <label className="mb-1 block text-xs font-semibold">
    1. Hizmet - Ana Kategori *
  </label>
  <SearchableCatalogSelect
    value={categorySlug}
    placeholder="Kategori ara veya seç"
    searchPlaceholder="Örn. hafriyat, teknoloji, market..."
    options={categories.map((category) => ({
      value: category.slug,
      label: category.name,
      keywords: category.services.join(" "),
    }))}
    onValueChange={(value) => {
      setCategorySlug(value);
      setServiceSlug("");
      setAdditionalCategorySlug("");
      setAdditionalServiceSlug("");
    }}
  />
</div>

        <div>
  <label className="mb-1 block text-xs font-semibold">
    1. Hizmet - Ana Hizmet / Alt Kategori *
  </label>
  <SearchableCatalogSelect
    value={serviceSlug}
    disabled={!selectedCategory}
    placeholder={
      selectedCategory
        ? "Hizmet ara veya seç"
        : "Önce kategori seç"
    }
    searchPlaceholder="Örn. hafriyat, ekskavatör, elektrikçi..."
    options={serviceOptions.map((service) => ({
      value: toSlug(service),
      label: service,
    }))}
    onValueChange={(value) => {
      setServiceSlug(value);
      setAdditionalCategorySlug("");
      setAdditionalServiceSlug("");
    }}
  />
</div>

        <div className="sm:col-span-2">
  <label className="mb-1 block text-xs font-semibold">
    Ek Hizmet{" "}
    <span className="font-normal text-muted-foreground">
      (isteğe bağlı, en fazla 1)
    </span>
  </label>
  <SearchableCatalogSelect
    value={additionalServiceSlug || "none"}
    disabled={!selectedCategory}
    placeholder="Ek hizmet ara veya seç"
    searchPlaceholder="Ek hizmet yazın..."
    options={[
      { value: "none", label: "Ek hizmet yok" },
      ...serviceOptions
        .filter((service) => toSlug(service) !== serviceSlug)
        .map((service) => ({
          value: toSlug(service),
          label: service,
        })),
    ]}
    onValueChange={(value) =>
      setAdditionalServiceSlug(value === "none" ? "" : value)
    }
  />
</div>

        <div>
          <label className="mb-2 block text-sm font-medium">
            Şifre *
          </label>
          <input
            type="password"
            className={inputClass}
            value={password}
            onChange={(event) =>
              setPassword(event.target.value)
            }
            autoComplete="new-password"
            placeholder="En az 6 karakter"
          />
          <p className="mt-2 text-xs leading-5 text-muted-foreground">
            En az 6 karakter olmalıdır.
          </p>
        </div>

        <div>
          <label className="mb-2 block text-sm font-medium">
            Şifre Tekrar *
          </label>
          <input
            type="password"
            className={inputClass}
            value={passwordAgain}
            onChange={(event) =>
              setPasswordAgain(event.target.value)
            }
            autoComplete="new-password"
          />
        </div>

        <div className="sm:col-span-2 space-y-3 rounded-2xl border border-border bg-muted/30 p-4">
          <label className="flex cursor-pointer items-start gap-3">
            <input
              type="checkbox"
              checked={termsAccepted}
              onChange={(event) => setTermsAccepted(event.target.checked)}
              className="mt-1 size-4 shrink-0 accent-primary"
            />
            <span className="text-sm leading-6">
              <Link
                href="/sozlesmeler/kullanim-kosullari"
                target="_blank"
                className="font-semibold text-primary underline-offset-4 hover:underline"
              >
                Kullanım ve Üyelik Koşulları
              </Link>{" "}
              metnini okudum ve kabul ediyorum. *
            </span>
          </label>

          <label className="flex cursor-pointer items-start gap-3">
            <input
              type="checkbox"
              checked={businessTermsAccepted}
              onChange={(event) =>
                setBusinessTermsAccepted(event.target.checked)
              }
              className="mt-1 size-4 shrink-0 accent-primary"
            />
            <span className="text-sm leading-6">
              <Link
                href="/sozlesmeler/isletme-kosullari"
                target="_blank"
                className="font-semibold text-primary underline-offset-4 hover:underline"
              >
                İşletme ve Hizmet Sağlayıcı Koşulları
              </Link>{" "}
              metnini okudum ve kabul ediyorum. *
            </span>
          </label>

          <div className="ml-7 rounded-xl border border-emerald-200 bg-emerald-50 p-3">
            <p className="text-sm font-bold text-emerald-900">
              İlk 500 İşletmeye 12 Ay Ücretsiz KOBİ Üyeliği
            </p>
            <p className="mt-1 text-xs leading-5 text-emerald-900">
              İlk 500 işletme kampanyası kapsamında, kontenjan uygunluğu
              ve kayıt koşullarının sağlanması hâlinde KOBİ paketinin
              ilk 12 ayı ücretsizdir. Üyelik otomatik yenilenmez.
              Kampanya hakkı, işletme kaydı tamamlandığında kesinleşir.
            </p>
          </div>

          <p className="pl-7 text-xs leading-5 text-muted-foreground">
            <Link
              href="/sozlesmeler/kvkk-aydinlatma"
              target="_blank"
              className="font-medium text-foreground underline underline-offset-4"
            >
              KVKK Aydınlatma Metni
            </Link>{" "}
            kayıt öncesinde erişiminize sunulmuştur. Bu metin bir sözleşme kabulü veya açık rıza değildir.
          </p>

          <p className="pl-7 text-xs leading-5 text-muted-foreground">
            <Link
              href="/sozlesmeler/gizlilik"
              target="_blank"
              className="underline underline-offset-4 hover:text-foreground"
            >
              Gizlilik Politikası
            </Link>{" "}
            ve{" "}
            <Link
              href="/sozlesmeler/cerez-politikasi"
              target="_blank"
              className="underline underline-offset-4 hover:text-foreground"
            >
              Çerez Politikası
            </Link>{" "}
            metinlerine dilediğiniz zaman ulaşabilirsiniz.
          </p>
        </div>
      </div>

      {legalModalDocument ? (
        <div
          className="fixed inset-0 z-[120] flex items-center justify-center bg-slate-950/60 p-3 sm:p-6"
          role="dialog"
          aria-modal="true"
          aria-labelledby="registration-legal-modal-title"
          onMouseDown={(event) => {
            if (event.target === event.currentTarget) {
              setLegalModalDocument(null);
            }
          }}
        >
          <div className="flex max-h-[92vh] w-full max-w-4xl flex-col overflow-hidden rounded-2xl bg-white shadow-2xl">
            <div className="flex items-start justify-between gap-4 border-b border-slate-200 px-5 py-4 sm:px-6">
              <div>
                <div className="text-xs font-bold uppercase tracking-wide text-orange-600">
                  Sözleşmeler ve Yasal Metinler
                </div>
                <h2
                  id="registration-legal-modal-title"
                  className="mt-1 font-display text-xl font-black text-slate-950 sm:text-2xl"
                >
                  {legalModalDocument.title}
                </h2>
                <p className="mt-1 text-xs leading-5 text-slate-500">
                  {legalModalDocument.summary}
                </p>
              </div>

              <button
                type="button"
                onClick={() => setLegalModalDocument(null)}
                className="grid size-10 shrink-0 place-items-center rounded-full border border-slate-200 text-xl text-slate-600 transition hover:bg-slate-100"
                aria-label="Sözleşmeyi kapat"
              >
                ×
              </button>
            </div>

            <div className="overflow-y-auto px-5 py-5 sm:px-6">
              <div className="space-y-6">
                {legalModalDocument.sections.map((section) => (
                  <section key={section.title}>
                    <h3 className="font-display text-base font-bold text-slate-950">
                      {section.title}
                    </h3>

                    <div className="mt-2 space-y-3">
                      {section.paragraphs.map((paragraph, index) => (
                        <p
                          key={`${section.title}-${index}`}
                          className="text-sm leading-6 text-slate-600"
                        >
                          {paragraph}
                        </p>
                      ))}
                    </div>
                  </section>
                ))}
              </div>
            </div>

            <div className="border-t border-slate-200 bg-slate-50 px-5 py-4 sm:px-6">
              <div className="flex justify-end">
                <button
                  type="button"
                  onClick={() => setLegalModalDocument(null)}
                  className="rounded-xl bg-orange-600 px-5 py-2.5 text-sm font-bold text-white transition hover:bg-orange-700"
                >
                  Okudum, Kapat
                </button>
              </div>
            </div>
          </div>
        </div>
      ) : null}

      {error && (
        <div className="mt-5 rounded-xl border border-red-200 bg-red-50 p-3 text-sm text-red-700">
          {error}
        </div>
      )}

      <Button
        type="submit"
        size="lg"
        className="mt-6 w-full"
        disabled={submitting || catalogLoading || !planReady}
      >
        {submitting
          ? "Kayıt oluşturuluyor..."
          : "İşletme Hesabını Oluştur ve Başvur"}
      </Button>
    </form>
  );
}

