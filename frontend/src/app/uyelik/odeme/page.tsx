"use client";

import { RegistrationProgress } from "@/components/auth/RegistrationProgress";
import { Suspense, useEffect, useLayoutEffect, useMemo, useRef, useState } from "react";
import { useRouter, useSearchParams } from "next/navigation";
import {
  BadgePercent,
  Check,
  CheckCircle2,
  CreditCard,
  ShieldCheck,
  X,
} from "lucide-react";

import { SiteLayout } from "@/components/site/SiteLayout";
import { MembershipPlanCards } from "@/components/membership/MembershipPlanCards";
import { apiBaseUrl } from "@/lib/api";
import { getAccessToken, getStoredUser, updateStoredUser, type AuthUser } from "@/lib/auth";
import {
  getLegalDocument,
  type LegalDocumentData,
} from "@/components/legal/legal-data";

type PlanCode = "kobi" | "avantaj" | "profesyonel";

type MembershipPlanPrice = {
  id: string;
  code: PlanCode;
  name: string;
  description: string;
  annualPrice: number;
  effectiveAnnualPrice: number;
  isCampaignActive: boolean;
  campaignName?: string | null;
  campaignDiscountPercent: number;
  campaignDiscountAmount: number;
  serviceLimit: number;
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
  serviceLimit: number;
  remainingDays: number;
  startsNewPeriod: boolean;
};

type UpgradeQuote = {
  canUpgrade: boolean;
  hasPendingOrder?: boolean;
  membershipId: string;
  currentPlan: {
    id: string;
    code: string;
    name: string;
    annualPrice: number;
    serviceLimit: number;
  };
  startsAtUtc: string;
  expiresAtUtc: string;
  calculatedAtUtc: string;
  options: UpgradeOption[];
};


type RenewalQuote = {
  membershipId: string;
  currentPlan: {
    id: string;
    code: string;
    name: string;
    serviceLimit: number;
  };
  startsAtUtc: string;
  expiresAtUtc: string;
  canRenew: boolean;
  hasPendingOrder: boolean;
  hasScheduledRenewal: boolean;
  renewal: {
    annualPrice: number;
    effectiveAnnualPrice: number;
    campaignName?: string | null;
    campaignDiscountPercent: number;
    serviceLimit: number;
    startsAtUtc: string;
    expiresAtUtc: string;
    isEarlyRenewal: boolean;
  };
};

type BankTransferOrder = {
  orderId: string;
  status: string;
  paymentStatus: string;
  finalAmount: number;
  currency: string;
  expiresAtUtc?: string;
  bankAccount: {
    bankName: string;
    accountHolder: string;
    iban: string;
    description: string;
  };
};

type BankTransferOrderResponse = Omit<BankTransferOrder, "bankAccount"> & {
  bankAccount: {
    bankName?: string;
    BankName?: string;
    accountHolder?: string;
    AccountHolder?: string;
    iban?: string;
    Iban?: string;
    description?: string;
    Description?: string;
  } | null;
};

function normalizeTransferOrder(data: BankTransferOrderResponse): BankTransferOrder {
  const bank = data.bankAccount;

  if (!data.orderId || !bank ||
      !Number.isFinite(data.finalAmount) ||
      data.finalAmount <= 0) {
    throw new Error("Ödeme bilgileri eksik.");
  }

  const bankAccount = {
    bankName: bank.bankName ?? bank.BankName ?? "",
    accountHolder: bank.accountHolder ?? bank.AccountHolder ?? "",
    iban: bank.iban ?? bank.Iban ?? "",
    description: bank.description ?? bank.Description ?? "",
  };

  if (Object.values(bankAccount).some(value => !value)) {
    throw new Error("Banka bilgileri eksik.");
  }

  return { ...data, bankAccount };
}

function formatLocationName(value?: string | null) {
  if (!value) return "";

  return value
    .replaceAll("-", " ")
    .split(" ")
    .filter(Boolean)
    .map((part) =>
      part.charAt(0).toLocaleUpperCase("tr-TR") +
      part.slice(1).toLocaleLowerCase("tr-TR"),
    )
    .join(" ");
}

type PromotionValidationResult = {
  valid: boolean;
  code: string;
  originalPrice: number;
  discountAmount: number;
  finalPrice: number;
  discountType: "percentage" | "fixed";
  discountValue: number;
};

type First500Availability = {
  available: boolean;
  remaining: number;
  planCode?: string;
  planName?: string;
  annualPrice?: number;
  durationMonths?: number;
};

function MembershipPaymentContent() {
  const router = useRouter();
  const searchParams = useSearchParams();
  const isUpgradeMode = searchParams.get("mode") === "upgrade";
  const isRenewalMode = searchParams.get("mode") === "renewal";
  const isExistingMembershipMode = isUpgradeMode || isRenewalMode;

  const [renewalQuote, setRenewalQuote] = useState<RenewalQuote | null>(null);
  const [renewalLoading, setRenewalLoading] = useState(isRenewalMode);
  const [renewalError, setRenewalError] = useState("");

  useEffect(() => {
    if (!isRenewalMode) return;

    const controller = new AbortController();

    async function loadRenewalQuote() {
      setRenewalLoading(true);
      setRenewalError("");
      setRenewalQuote(null);

      try {
        const token = getAccessToken();

        if (!token) {
          router.replace("/giris");
          return;
        }

        const response = await fetch(
          `${apiBaseUrl}/api/membership-renewals/options`,
          {
            headers: { Authorization: `Bearer ${token}` },
            cache: "no-store",
            signal: controller.signal,
          }
        );

        const data = await response.json();

        if (!response.ok)
          throw new Error(data.message || "Yenileme bilgileri alınamadı.");

        if (!controller.signal.aborted)
          setRenewalQuote(data as RenewalQuote);
      } catch (error) {
        if (!controller.signal.aborted)
          setRenewalError(error instanceof Error
            ? error.message : "Yenileme bilgileri alınamadı.");
      } finally {
        if (!controller.signal.aborted)
          setRenewalLoading(false);
      }
    }

    void loadRenewalQuote();
    return () => controller.abort();
  }, [isRenewalMode, router]);
  const targetPlanId = searchParams.get("planId") ?? "";

  const [upgradeQuote, setUpgradeQuote] =
    useState<UpgradeQuote | null>(null);
  const [upgradeLoading, setUpgradeLoading] = useState(isUpgradeMode);
  const [upgradeError, setUpgradeError] = useState("");

  const selectedUpgrade = upgradeQuote?.options.find(
    option => option.id === targetPlanId
  );

  useEffect(() => {
    if (!isUpgradeMode) return;

    const controller = new AbortController();

    async function loadUpgradeQuote() {
      setUpgradeLoading(true);
      setUpgradeError("");
      setUpgradeQuote(null);

      try {
        const token = getAccessToken();

        if (!token) {
          router.replace("/giris");
          return;
        }

        const response = await fetch(
          `${apiBaseUrl}/api/membership-upgrades/options`,
          {
            headers: { Authorization: `Bearer ${token}` },
            cache: "no-store",
            signal: controller.signal,
          }
        );

        const data = await response.json();

        if (!response.ok) {
          throw new Error(data.message || "Paket bilgileri alınamadı.");
        }

        if (!controller.signal.aborted) {
          setUpgradeQuote(data);
        }
      } catch (error) {
        if (!controller.signal.aborted) {
          setUpgradeError(error instanceof Error
            ? error.message : "Paket bilgileri alınamadı.");
        }
      } finally {
        if (!controller.signal.aborted) {
          setUpgradeLoading(false);
        }
      }
    }

    void loadUpgradeQuote();
    return () => controller.abort();
  }, [isUpgradeMode, targetPlanId, router]);


  const [first500, setFirst500] = useState<First500Availability | null>(null);
  const [campaignChecking, setCampaignChecking] = useState(true);
  const [campaignError, setCampaignError] = useState("");
  const [promoCode, setPromoCode] = useState("");
  const [promoApplying, setPromoApplying] = useState(false);
  const promoRequestRef = useRef<AbortController | null>(null);
  const [promoResult, setPromoResult] =
    useState<PromotionValidationResult | null>(null);
  const [promoError, setPromoError] = useState("");
  const [paymentMessage, setPaymentMessage] = useState("");
  const [transferOrder, setTransferOrder] =
    useState<BankTransferOrder | null>(null);
  const [currentTime, setCurrentTime] = useState(0);

  const transferExpired = Boolean(
    transferOrder &&
    transferOrder.paymentStatus !== "reported" &&
    (transferOrder.status === "expired" ||
      (transferOrder.expiresAtUtc &&
        Date.parse(transferOrder.expiresAtUtc) <= currentTime))
  );

  useEffect(() => {
    if (!transferOrder?.expiresAtUtc) return;

    const timer = window.setInterval(() => {
      setCurrentTime(Date.now());
    }, 1000);

    return () => window.clearInterval(timer);
  }, [transferOrder?.expiresAtUtc]);

  const [transferOpen, setTransferOpen] = useState(false);
  const [transferBusy, setTransferBusy] = useState(false);
  const [transferLoading, setTransferLoading] = useState(true);
  const [transferError, setTransferError] = useState("");
  const [copyMessage, setCopyMessage] = useState("");

  useEffect(() => {
    const controller = new AbortController();

    async function loadCurrentOrder() {
      try {
        const token = getAccessToken();
        if (!token) return;

        const response = await fetch(
          `${apiBaseUrl}/api/membership-orders/current`,
          {
            headers: { Authorization: `Bearer ${token}` },
            cache: "no-store",
            signal: controller.signal,
          },
        );

        if (!response.ok) {
          throw new Error("Mevcut ödeme bilgileri alınamadı.");
        }

        const data = await response.json();

        if (data.order && !controller.signal.aborted) {
          setTransferOrder(normalizeTransferOrder(data.order));
          setTransferOpen(true);
        }
      } catch (error) {
        if (!controller.signal.aborted) {
          setTransferError(error instanceof Error
            ? error.message : "Ödeme bilgileri alınamadı.");
        }
      } finally {
        if (!controller.signal.aborted) {
          setTransferLoading(false);
        }
      }
    }

    void loadCurrentOrder();
    return () => controller.abort();
  }, []);
  const [completingRegistration, setCompletingRegistration] =
    useState(false);
  const [billingOpen] = useState(true);
  const [billingSaved, setBillingSaved] = useState(false);
  const [billingLoading, setBillingLoading] = useState(true);
  const [billingSaving, setBillingSaving] = useState(false);
  const [billingError, setBillingError] = useState("");
  const [legalAccepted, setLegalAccepted] = useState(false);
  const [legalModalDocument, setLegalModalDocument] =
    useState<LegalDocumentData | null>(null);

  const [billing, setBilling] = useState({
    billingType: "individual",
    nameOrTitle: "",
    fullName: "",
    taxOffice: "",
    identityNumber: "",
    taxNumber: "",
    email: "",
    phone: "",
    address: "",
    city: "",
    district: "",
  });

  const planCode = useMemo<PlanCode>(() => {
    const fromUrl = searchParams.get("paket")?.trim().toLowerCase();

    if (
      fromUrl === "kobi" ||
      fromUrl === "avantaj" ||
      fromUrl === "profesyonel"
    ) {
      return fromUrl;
    }

    if (typeof window !== "undefined") {
      const stored = sessionStorage
        .getItem("neyeihtiyacvar.selectedPlanCode")
        ?.trim()
        .toLowerCase();

      if (
        stored === "kobi" ||
        stored === "avantaj" ||
        stored === "profesyonel"
      ) {
        return stored;
      }
    }

    return "kobi";
  }, [searchParams]);

  const paymentContext = JSON.stringify([
    isUpgradeMode,
    isRenewalMode,
    targetPlanId,
    planCode,
  ]);

  const [previousPaymentContext, setPreviousPaymentContext] =
    useState(paymentContext);

  if (previousPaymentContext !== paymentContext) {
    setPreviousPaymentContext(paymentContext);
    setPromoApplying(false);
    setPromoCode("");
    setPromoResult(null);
    setPromoError("");
    setLegalAccepted(false);
  }

  useLayoutEffect(() => {
    sessionStorage.removeItem("neyeihtiyacvar.appliedPromotion");

    return () => {
      promoRequestRef.current?.abort();
      promoRequestRef.current = null;
    };
  }, [paymentContext]);

  const [livePlans, setLivePlans] = useState<MembershipPlanPrice[]>([]);
  const [plansLoading, setPlansLoading] = useState(true);
  const [plansError, setPlansError] = useState("");

  useEffect(() => {
    if (isExistingMembershipMode) return;

    const controller = new AbortController();

    async function loadPlans() {
      setPlansLoading(true);
      setPlansError("");
      setLivePlans([]);

      try {
        const response = await fetch(
          `${apiBaseUrl}/api/membership-plans`,
          {
            cache: "no-store",
            signal: controller.signal,
          }
        );

        if (!response.ok) {
          throw new Error("Guncel paket bilgileri alinamadi.");
        }

        const data = await response.json();

        if (!Array.isArray(data) || data.some(item =>
          !Number.isFinite(item.annualPrice) ||
          !Number.isFinite(item.effectiveAnnualPrice) ||
          item.annualPrice <= 0 ||
          item.effectiveAnnualPrice < 0 ||
          item.effectiveAnnualPrice > item.annualPrice
        )) {
          throw new Error("Paket fiyat bilgileri gecersiz.");
        }

        if (!controller.signal.aborted) {
          setLivePlans(data);
        }
      } catch {
        if (!controller.signal.aborted) {
          setPlansError("Güncel paket bilgileri alınamadı.");
        }
      } finally {
        if (!controller.signal.aborted) {
          setPlansLoading(false);
        }
      }
    }

    void loadPlans();
    return () => controller.abort();
  }, [isExistingMembershipMode, planCode]);

  const livePlan = livePlans.find(item => item.code === planCode);

  const giftMode = !isExistingMembershipMode && planCode === "kobi" && first500?.available === true;
  const campaignPending = !isExistingMembershipMode && planCode === "kobi" && campaignChecking;
  const campaignUnavailable = !isExistingMembershipMode && planCode === "kobi" && !campaignChecking && !giftMode;

  const registrationNames = useMemo(() => {
    if (isExistingMembershipMode || typeof window === "undefined") {
      return { businessName: "", applicantName: "" };
    }

    let draft: {
      businessName?: string;
      applicantName?: string;
    } | null = null;

    try {
      const raw =
        sessionStorage.getItem("neyeihtiyacvar.businessRegistrationDraft") ??
        localStorage.getItem("neyeihtiyacvar.businessRegistrationDraft");

      if (raw) draft = JSON.parse(raw);
    } catch {
      draft = null;
    }

    return {
      businessName: draft?.businessName?.trim() || "",
      applicantName:
        draft?.applicantName?.trim() ||
        getStoredUser()?.displayName?.trim() ||
        "",
    };
  }, []);

  useEffect(() => {
    const token = getAccessToken();
    const user = getStoredUser();

    let registrationDraft: {
      businessName?: string;
      applicantName?: string;
    } | null = null;

    try {
      const rawDraft =
        sessionStorage.getItem("neyeihtiyacvar.businessRegistrationDraft") ??
        localStorage.getItem("neyeihtiyacvar.businessRegistrationDraft");

      if (!isExistingMembershipMode && rawDraft) {
        registrationDraft = JSON.parse(rawDraft);
      }
    } catch {
      registrationDraft = null;
    }

    const businessName = registrationDraft?.businessName?.trim() || "";
    const applicantName =
      registrationDraft?.applicantName?.trim() ||
      user?.displayName?.trim() ||
      "";

    const profileTimer = window.setTimeout(() => {
      setBilling((current) => ({
        ...current,
        nameOrTitle:
          current.nameOrTitle ||
          (current.billingType === "individual"
            ? applicantName
            : businessName || applicantName),
        fullName: current.fullName || applicantName,
        email: current.email || user?.email?.trim() || "",
        phone: current.phone || user?.phoneNumber?.trim() || "",
        city: current.city || formatLocationName(user?.citySlug?.trim()),
        district: current.district || formatLocationName(user?.districtSlug?.trim()),
      }));
    }, 0);
    if (!token) {
      queueMicrotask(() => setBillingLoading(false));
      return;
    }

    let cancelled = false;
    void (async () => {
      try {
        const response = await fetch(`${apiBaseUrl}/api/billing-information`, {
          headers: { Authorization: `Bearer ${token}` },
        });
        if (!response.ok) return;
        const body = await response.text();
        const data = body ? JSON.parse(body) : null;
        if (!cancelled && data) {
          setBilling({
            billingType: data.billingType ?? "individual",
            nameOrTitle: data.nameOrTitle ?? "",
            fullName: data.fullName ?? "",
            taxOffice: data.taxOffice ?? "",
            identityNumber: data.identityNumber ?? "",
            taxNumber: data.taxNumber ?? "",
            email: data.email ?? "",
            phone: data.phone ?? "",
            address: data.address ?? "",
            city: data.city ?? "",
            district: data.district ?? "",
          });
          setBillingSaved(true);
        }
      } finally {
        if (!cancelled) queueMicrotask(() => setBillingLoading(false));
      }
    })();

    return () => { cancelled = true; window.clearTimeout(profileTimer); };
  }, []);

  useEffect(() => {
    if (isExistingMembershipMode) return;

    const controller = new AbortController();

    void (async () => {
      try {
        const response = await fetch(
          `${apiBaseUrl}/api/promotions/first500/availability`,
          { signal: controller.signal, cache: "no-store" },
        );

        if (!response.ok) {
          throw new Error("Kampanya bilgisi alınamadı.");
        }

        const data = (await response.json()) as First500Availability;
        if (controller.signal.aborted) return;

        if (
          data.available === true &&
          data.remaining > 0 &&
          data.planCode === "kobi" &&
          data.durationMonths === 12 &&
          typeof data.annualPrice === "number"
        ) {
          setFirst500(data);
          setCampaignError("");
        } else {
          setFirst500(null);
          setCampaignError("İlk 500 işletme kampanyası şu anda kullanılamıyor. Ücretsiz kayıt için kampanya durumunu kontrol edin.");
        }
      } catch {
        if (!controller.signal.aborted) {
          setCampaignError("Ücretsiz paket bilgisi doğrulanamadı. Fatura bilgisi girmeden önce bağlantıyı kontrol edip sayfayı yenileyin.");
        }
      } finally {
        if (!controller.signal.aborted) setCampaignChecking(false);
      }
    })();

    return () => controller.abort();
  }, [isExistingMembershipMode]);

  function changePlan(code: PlanCode) {
    if (promoApplying || transferBusy || transferOrder) return;
    sessionStorage.setItem("neyeihtiyacvar.selectedPlanCode", code);
    router.replace(
      `/uyelik/odeme?paket=${encodeURIComponent(code)}`,
    );
  }
  async function applyPromotionCode() {
    if (!isExistingMembershipMode && (plansLoading || plansError || !livePlan)) {
      setPromoError("Güncel paket bilgileri doğrulanamadı.");
      return;
    }

    setLegalAccepted(false);

    if (isRenewalMode && (!renewalQuote?.canRenew || renewalLoading || renewalError)) {
      setPromoError("Yenileme bilgileri doğrulanamadı.");
      return;
    }

    if (isUpgradeMode && (!selectedUpgrade || !upgradeQuote?.canUpgrade)) {
      setPromoError("Geçerli bir üst paket seçiniz.");
      return;
    }
    if (!billingSaved) {
      setPromoError("Önce fatura bilgilerini kaydetmelisin.");
      return;
    }

    const cleanCode = promoCode.trim().toUpperCase();

    setPromoError("");
    setPromoResult(null);

    if (!cleanCode) {
      setPromoError("Promosyon kodunu girin.");
      return;
    }

    promoRequestRef.current?.abort();
    const controller = new AbortController();
    promoRequestRef.current = controller;
    setPromoApplying(true);

    try {
      const token = getAccessToken();

      if (isExistingMembershipMode && !token) {
        router.replace("/giris");
        return;
      }

      const response = await fetch(
        isRenewalMode
          ? `${apiBaseUrl}/api/membership-renewals/validate-promotion`
          : isUpgradeMode
            ? `${apiBaseUrl}/api/membership-upgrades/validate-promotion`
            : `${apiBaseUrl}/api/promotions/validate`,
        {
          method: "POST",
          signal: controller.signal,
          headers: {
            "Content-Type": "application/json",
            ...(isExistingMembershipMode ? { Authorization: `Bearer ${token}` } : {}),
          },
          body: JSON.stringify(isRenewalMode
            ? { code: cleanCode }
            : isUpgradeMode
              ? { code: cleanCode, targetPlanId }
              : { code: cleanCode, planCode }),
        },
      );

      const data = await response.json();

      if (controller.signal.aborted ||
          promoRequestRef.current !== controller) return;

      if (!response.ok) {
        setPromoError(
          data?.message ?? "Promosyon kodu uygulanamadı.",
        );
        sessionStorage.removeItem(
          "neyeihtiyacvar.appliedPromotion",
        );
        return;
      }

      const result = data as PromotionValidationResult;

      if (isRenewalMode && (
        !result.valid ||
        result.originalPrice !== renewalQuote?.renewal.effectiveAnnualPrice ||
        !Number.isFinite(result.finalPrice) ||
        result.finalPrice <= 0
      )) {
        setPromoError("Yenileme fiyatı doğrulanamadı. Sayfayı yenileyiniz.");
        return;
      }

      setPromoResult(result);

      if (isExistingMembershipMode) return;

      sessionStorage.setItem(
        "neyeihtiyacvar.appliedPromotion",
        JSON.stringify({
          code: result.code,
          planCode,
          originalPrice: result.originalPrice,
          discountAmount: result.discountAmount,
          finalPrice: result.finalPrice,
        }),
      );
    } catch {
      if (controller.signal.aborted ||
          promoRequestRef.current !== controller) return;

      setPromoError(
        "Promosyon kodu kontrol edilirken sunucuya bağlanılamadı.",
      );
    } finally {
      if (promoRequestRef.current === controller) {
        promoRequestRef.current = null;
        setPromoApplying(false);
      }
    }
  }

  async function completeFreeRegistration(autoCampaign = false) {
    if (isExistingMembershipMode) return;

    if (completingRegistration || transferLoading || transferBusy || transferOrder || promoApplying) return;

    if (plansLoading || plansError || !livePlan) {
      setPromoError("Güncel paket bilgileri doğrulanamadı.");
      return;
    }

    if (!autoCampaign && promoResult &&
        promoResult.originalPrice !== livePlan.effectiveAnnualPrice) {
      setPromoResult(null);
      setLegalAccepted(false);
      setPromoError("Paket fiyatı değişti. Promosyonu tekrar uygulayınız.");
      return;
    }

    if (autoCampaign) {
      if (planCode !== "kobi" || !first500?.available || first500.remaining <= 0) {
        setPromoError("Hediye kampanyası bu paket için kullanılamıyor.");
        return;
      }
    } else if (!promoResult || promoResult.finalPrice !== 0) {
      return;
    }

    if (!autoCampaign && (!billingSaved || billingLoading || billingSaving)) {
      setPromoError("Önce fatura bilgilerini kaydetmelisin.");
      return;
    }

    if (!legalAccepted) {
      setPromoError(
        "Devam etmek için Ücretli İşletme Üyeliği ve Dijital Vitrin Sözleşmesini kabul etmelisin.",
      );
      return;
    }

    const token = getAccessToken();

    if (!token) {
      router.replace("/giris");
      return;
    }

    const rawDraft =
      sessionStorage.getItem("neyeihtiyacvar.businessRegistrationDraft") ??
      localStorage.getItem("neyeihtiyacvar.businessRegistrationDraft");

    if (!rawDraft) {
      setPromoError(
        "Kayıt bilgileri bulunamadı. İşletme kaydını yeniden başlatın.",
      );
      return;
    }

    let draft: {
      businessName: string;
      applicantName: string;
      phoneNumber: string;
      citySlug: string;
      districtSlug: string;
      publicAddress?: string | null;
      latitude?: number | null;
      longitude?: number | null;
      categorySlug: string;
      serviceSlug: string;
      additionalCategorySlug?: string | null;
      additionalServiceSlug: string | null;
    };

    try {
      draft = JSON.parse(rawDraft) as typeof draft;
    } catch {
      setPromoError(
        "Kayıt bilgileri okunamadı. İşletme kaydını yeniden başlatın.",
      );
      return;
    }

    setCompletingRegistration(true);
    setPromoError("");

    try {
      if (autoCampaign) {
        const availabilityResponse = await fetch(
          `${apiBaseUrl}/api/promotions/first500/availability`,
          { cache: "no-store" },
        );

        if (!availabilityResponse.ok) {
          setPromoError("Kampanya kontenjanı şu anda doğrulanamıyor.");
          return;
        }

        const availability =
          (await availabilityResponse.json()) as First500Availability;

        if (
          !availability.available ||
          availability.remaining <= 0 ||
          availability.planCode !== "kobi"
        ) {
          setFirst500(null);
          setPromoError("Hediye kampanyasının kontenjanı dolmuş olabilir.");
          return;
        }
      }

      const response = await fetch(
        `${apiBaseUrl}/api/provider-applications/complete-free`,
        {
          method: "POST",
          headers: {
            Authorization: `Bearer ${token}`,
            "Content-Type": "application/json",
          },
          body: JSON.stringify({
            promotionCode: autoCampaign ? "AUTO-FIRST500" : promoResult!.code,
            planCode,
            ...draft,
            legalAccepted: true,
          }),
        },
      );

      const responseBody = await response.text();
      let data: { message?: string } | null = null;
      try {
        data = responseBody ? JSON.parse(responseBody) : null;
      } catch {
        data = null;
      }

      if (!response.ok) {
        setPromoError(
          data?.message ?? `Kayıt işlemi tamamlanamadı (HTTP ${response.status}).`,
        );
        return;
      }

      sessionStorage.removeItem(
        "neyeihtiyacvar.businessRegistrationDraft",
      );
      localStorage.removeItem(
        "neyeihtiyacvar.businessRegistrationDraft",
      );
      sessionStorage.removeItem(
        "neyeihtiyacvar.appliedPromotion",
      );

      const meResponse = await fetch(`${apiBaseUrl}/api/auth/me`, {
        headers: { Authorization: `Bearer ${token}` },
        cache: "no-store",
      });

      if (!meResponse.ok) {
        setPromoError(
          "İşletme kaydı tamamlandı ancak oturum güncellenemedi. Lütfen yeniden giriş yapın.",
        );
        return;
      }

      const meData = (await meResponse.json()) as AuthUser;
      const refreshedUser = meData;
      if (!refreshedUser || refreshedUser.role !== "provider") {
        setPromoError(
          "İşletme kaydı tamamlandı ancak işletme yetkisi doğrulanamadı. Lütfen yeniden giriş yapın.",
        );
        return;
      }

      updateStoredUser(refreshedUser);
      router.replace("/panel?kayit=tamamlandi&promosyon=1");
    } catch {
      setPromoError(
        "Kayıt tamamlanırken sunucuya bağlanılamadı.",
      );
    } finally {
      setCompletingRegistration(false);
    }
  }

  async function saveBillingInformation() {
    const identityDigits = billing.identityNumber.replace(/\D/g, "");
    const taxDigits = billing.taxNumber.replace(/\D/g, "");

    if (!billing.nameOrTitle.trim()) {
      setBillingError("İsim Soyisim / Unvan zorunludur.");
      return false;
    }

    if (billing.billingType === "individual") {
      if (identityDigits.length !== 11) {
        setBillingError("T.C. Kimlik No 11 haneli olmalıdır.");
        return false;
      }
    }

    if (billing.billingType === "sole_proprietorship") {
      if (!billing.fullName.trim()) {
        setBillingError("Şahıs işletmesi için Ad Soyad zorunludur.");
        return false;
      }

      if (!identityDigits && !taxDigits) {
        setBillingError(
          "Şahıs işletmesi için T.C. Kimlik No veya Vergi Kimlik No bilgilerinden en az birini girin.",
        );
        return false;
      }

      if (identityDigits && identityDigits.length !== 11) {
        setBillingError("T.C. Kimlik No 11 haneli olmalıdır.");
        return false;
      }

      if (taxDigits && taxDigits.length !== 10) {
        setBillingError("Vergi Kimlik No 10 haneli olmalıdır.");
        return false;
      }

      if (!billing.taxOffice.trim()) {
        setBillingError("Şahıs işletmesi için vergi dairesi zorunludur.");
        return false;
      }
    }

    if (billing.billingType === "corporate") {
      if (taxDigits.length !== 10) {
        setBillingError("Vergi Kimlik No 10 haneli olmalıdır.");
        return false;
      }

      if (!billing.taxOffice.trim()) {
        setBillingError("Şirket için vergi dairesi zorunludur.");
        return false;
      }
    }

    if (!billing.email.trim()) {
      setBillingError("E-posta zorunludur.");
      return false;
    }
    if (!billing.phone.trim()) {
      setBillingError("Telefon zorunludur.");
      return false;
    }
    if (!billing.city.trim()) {
      setBillingError("İl zorunludur.");
      return false;
    }
    if (!billing.district.trim()) {
      setBillingError("İlçe zorunludur.");
      return false;
    }
    if (!billing.address.trim()) {
      setBillingError("Fatura adresi zorunludur.");
      return false;
    }

    const token = getAccessToken();
    if (!token) {
      router.replace("/giris");
      return false;
    }

    setBillingSaving(true);
    setBillingError("");
    setPromoError("");

    try {
      const response = await fetch(`${apiBaseUrl}/api/billing-information`, {
        method: "PUT",
        headers: {
          Authorization: `Bearer ${token}`,
          "Content-Type": "application/json",
        },
        body: JSON.stringify(billing),
      });
      const data = await response.json();

      if (!response.ok) {
        setBillingSaved(false);
        setBillingError(data?.message ?? "Fatura bilgileri kaydedilemedi.");
        return false;
      }

      setBillingSaved(true);
      return true;
    } catch {
      setBillingSaved(false);
      setBillingError("Fatura bilgileri kaydedilirken sunucuya bağlanılamadı.");
      return false;
    } finally {
      setBillingSaving(false);
    }
  }

  async function continueToPayment() {
    if (transferBusy || transferLoading || promoApplying) return;

    if (transferOrder) {
      setTransferOpen(true);
      return;
    }

    if (!isExistingMembershipMode && (plansLoading || plansError || !livePlan)) {
      setPromoError("Güncel paket fiyatı doğrulanamadı.");
      return;
    }

    if (!isExistingMembershipMode && promoResult &&
        promoResult.originalPrice !== livePlan?.effectiveAnnualPrice) {
      setPromoResult(null);
      setLegalAccepted(false);
      setPromoError("Paket fiyatı değişti. Sayfayı yenileyerek promosyonu tekrar uygulayınız.");
      return;
    }

    if (!billingSaved) {
      setBillingError("Önce fatura bilgilerini kaydetmelisin.");
      return;
    }

    if (!legalAccepted) {
      setPromoError("Devam etmek için sözleşmeleri kabul etmelisin.");
      return;
    }

    const token = getAccessToken();

    if (!token) {
      router.replace("/giris");
      return;
    }

    setTransferBusy(true);
    setTransferError("");
    setPromoError("");

    try {
      if (isRenewalMode) {
        if (!renewalQuote?.canRenew || renewalLoading || renewalError) {
          throw new Error("Üyelik yenileme bilgileri doğrulanamadı.");
        }

        if (promoResult &&
            promoResult.originalPrice !== renewalQuote.renewal.effectiveAnnualPrice) {
          setPromoResult(null);
          setLegalAccepted(false);
          throw new Error("Yenileme fiyatı değişti. Promosyonu tekrar uygulayınız.");
        }

        const response = await fetch(
          `${apiBaseUrl}/api/membership-renewals/orders`,
          {
            method: "POST",
            headers: {
              Authorization: `Bearer ${token}`,
              "Content-Type": "application/json",
            },
            body: JSON.stringify({
              membershipId: renewalQuote.membershipId,
              planId: renewalQuote.currentPlan.id,
              membershipStartsAtUtc: renewalQuote.startsAtUtc,
              membershipExpiresAtUtc: renewalQuote.expiresAtUtc,
              expectedAmount: promoResult?.finalPrice ??
                renewalQuote.renewal.effectiveAnnualPrice,
              promotionCode: promoResult?.code ?? null,
              legalAccepted: true,
            }),
          },
        );

        const data = await response.json();

        if (!response.ok) {
          throw new Error(data?.message || "Yenileme siparişi oluşturulamadı.");
        }

        setTransferOrder(normalizeTransferOrder(data));
        setTransferOpen(true);
        return;
      }

      if (isUpgradeMode) {
        if (!upgradeQuote?.canUpgrade || !selectedUpgrade || upgradeLoading || upgradeError) {
          throw new Error("Paket yükseltme bilgileri doğrulanamadı.");
        }

        const response = await fetch(
          `${apiBaseUrl}/api/membership-upgrades/orders`,
          {
            method: "POST",
            headers: {
              Authorization: `Bearer ${token}`,
              "Content-Type": "application/json",
            },
            body: JSON.stringify({
              membershipId: upgradeQuote.membershipId,
              previousPlanId: upgradeQuote.currentPlan.id,
              targetPlanId: selectedUpgrade.id,
              membershipStartsAtUtc: upgradeQuote.startsAtUtc,
              membershipExpiresAtUtc: upgradeQuote.expiresAtUtc,
              expectedAmount: promoResult?.finalPrice ?? selectedUpgrade.payableAmount,
              promotionCode: promoResult?.code ?? null,
              legalAccepted: true,
            }),
          },
        );

        const data = await response.json();

        if (!response.ok) {
          throw new Error(data?.message || "Yükseltme siparişi oluşturulamadı.");
        }

        setTransferOrder(normalizeTransferOrder(data));
        setTransferOpen(true);
        return;
      }

      const raw =
        sessionStorage.getItem("neyeihtiyacvar.businessRegistrationDraft") ??
        localStorage.getItem("neyeihtiyacvar.businessRegistrationDraft");

      if (!raw) {
        throw new Error("İşletme kayıt bilgileri bulunamadı.");
      }

      const draft = JSON.parse(raw);

      const response = await fetch(
        `${apiBaseUrl}/api/membership-orders/`,
        {
          method: "POST",
          headers: {
            Authorization: `Bearer ${token}`,
            "Content-Type": "application/json",
          },
          body: JSON.stringify({
            planCode,
            expectedAmount: promoResult?.finalPrice ?? livePlan!.effectiveAnnualPrice,
            promotionCode: promoResult?.code ?? null,
            registrationDraft: {
              ...draft,
              categorySlug: draft.categorySlug ?? "",
              serviceSlug: draft.serviceSlug ?? "",
            },
            legalAccepted: true,
          }),
        },
      );

      const data = await response.json();

      if (!response.ok) {
        throw new Error(data?.message || "Ödeme siparişi oluşturulamadı.");
      }

      const order = normalizeTransferOrder(data);
      setTransferOrder(order);
      setTransferOpen(true);
    } catch (error) {
      const message = error instanceof Error
        ? error.message : "Ödeme işlemi başlatılamadı.";

      if (isExistingMembershipMode) {
        setTransferError(message);
      } else {
        setPromoError(message);
      }
    } finally {
      setTransferBusy(false);
    }
  }

  async function reportTransferPayment() {
    if (!transferOrder || transferBusy ||
        transferOrder.status === "expired" ||
        transferOrder.paymentStatus !== "awaiting_transfer") return;

    if (transferOrder.expiresAtUtc &&
        Date.parse(transferOrder.expiresAtUtc) <= Date.now()) {
      setCurrentTime(Date.now());
      return;
    }

    const token = getAccessToken();

    if (!token) {
      router.replace("/giris");
      return;
    }

    if (!window.confirm(
      "Havale/EFT işlemini gerçekleştirdiniz mi?"
    )) return;

    if (transferOrder.expiresAtUtc &&
        Date.parse(transferOrder.expiresAtUtc) <= Date.now()) {
      setCurrentTime(Date.now());
      return;
    }

    setTransferBusy(true);
    setTransferError("");

    try {
      const response = await fetch(
        `${apiBaseUrl}/api/membership-orders/${transferOrder.orderId}/report-payment`,
        {
          method: "POST",
          headers: { Authorization: `Bearer ${token}` },
        },
      );

      const data = await response.json();

      if (!response.ok) {
        throw new Error(data?.message || "Ödeme bildirimi gönderilemedi.");
      }

      setTransferOrder(current => current
        ? { ...current, paymentStatus: "reported" }
        : current);
    } catch (error) {
      setTransferError(error instanceof Error
        ? error.message : "Ödeme bildirimi gönderilemedi.");
    } finally {
      setTransferBusy(false);
    }
  }

  async function copyTransferValue(value: string) {
    try {
      await navigator.clipboard.writeText(value);
      setCopyMessage("Kopyalandı.");
    } catch {
      setCopyMessage("Kopyalanamadı. Bilgiyi elle kopyalayabilirsiniz.");
    }
  }

  return (
    <SiteLayout>
      <section className="section-shell py-5 sm:py-6">
        <div className="mx-auto max-w-2xl">
          {!isExistingMembershipMode && <RegistrationProgress current={6} />}

          {!giftMode && !campaignPending && !campaignUnavailable ? (
          <div className="text-center">
            <p className="text-xs font-bold uppercase tracking-[0.14em] text-primary">
              {isRenewalMode ? "ÜYELİK / YENİLEME" : isUpgradeMode ? "ÜYELİK / PAKET YÜKSELTME" : "ÜYELİK / SON ADIM"}
            </p>
            <h1 className="mt-1 font-display text-2xl font-bold">
              {isRenewalMode ? "Üyeliğinizi Yenileyin" : isUpgradeMode ? "Paketinizi Yükseltin" : "Paketini kontrol et"}
            </h1>
            <p className="mt-1 text-sm text-muted-foreground">
              {isRenewalMode
                ? "Fatura bilgilerinizi ve yeni üyelik döneminizi kontrol edin."
                : isUpgradeMode
                ? "Fatura bilgilerinizi ve yeni paketinizi kontrol edin."
                : "Fatura bilgilerini tamamla ve üyelik işlemini onayla."}
            </p>
          </div>

          ) : null}

          <div className="mt-3 rounded-[22px] border border-border bg-card p-4 shadow-sm">
            {campaignPending ? (
              <p role="status" className="rounded-xl bg-muted p-4 text-sm">Ücretsiz KOBİ paketi kontrol ediliyor...</p>
            ) : null}
            {campaignUnavailable ? (
              <p role="alert" className="rounded-xl border border-amber-200 bg-amber-50 p-4 text-sm text-amber-900">{campaignError}</p>
            ) : null}
            {!giftMode && !campaignPending && !campaignUnavailable && billingOpen ? (
              <div className="mt-3 border-t border-border pt-3">
                <div className="mb-3">
                  <div className="text-sm font-bold">Fatura Bilgileri</div>
                  <p className="mt-1 text-xs text-muted-foreground">
                    Ödemeye devam etmeden önce fatura bilgilerinizi doldurun.
                  </p>
                </div>

                <div className="mb-3 grid grid-cols-1 gap-2 sm:grid-cols-3">
                  <button
                    type="button"
                    onClick={() =>
                      setBilling((current) => ({
                        ...current,
                        billingType: "individual",
                        nameOrTitle: billingSaved
                          ? current.nameOrTitle
                          : registrationNames.applicantName || current.nameOrTitle,
                        taxOffice: "",
                        taxNumber: "",
                      }))
                    }
                    className={`rounded-xl border px-3 py-2 text-sm font-semibold ${
                      billing.billingType === "individual"
                        ? "border-orange-500 bg-orange-50"
                        : "border-border"
                    }`}
                  >
                    Bireysel
                  </button>

                  <button
                    type="button"
                    onClick={() =>
                      setBilling((current) => ({
                        ...current,
                        billingType: "sole_proprietorship",
                        fullName: billingSaved
                          ? current.fullName
                          : registrationNames.applicantName || current.fullName,
                        nameOrTitle: billingSaved
                          ? current.nameOrTitle
                          : registrationNames.businessName || current.nameOrTitle,
                      }))
                    }
                    className={`rounded-xl border px-3 py-2 text-sm font-semibold ${
                      billing.billingType === "sole_proprietorship"
                        ? "border-orange-500 bg-orange-50"
                        : "border-border"
                    }`}
                  >
                    Şahıs İşletmesi
                  </button>

                  <button
                    type="button"
                    onClick={() =>
                      setBilling((current) => ({
                        ...current,
                        billingType: "corporate",
                        identityNumber: "",
                        nameOrTitle: billingSaved
                          ? current.nameOrTitle
                          : registrationNames.businessName || current.nameOrTitle,
                      }))
                    }
                    className={`rounded-xl border px-3 py-2 text-sm font-semibold ${
                      billing.billingType === "corporate"
                        ? "border-orange-500 bg-orange-50"
                        : "border-border"
                    }`}
                  >
                    Şirket
                  </button>
                </div>

                <div className="grid gap-3 sm:grid-cols-2">

                  {billing.billingType === "sole_proprietorship" ? (
                    <>
                      <input
                        className="h-10 rounded-xl border border-input bg-background px-3 text-sm"
                        placeholder="Ad Soyad *"
                        value={billing.fullName}
                        onChange={(event) =>
                          setBilling((current) => ({
                            ...current,
                            fullName: event.target.value,
                          }))
                        }
                      />

                      <input
                        className="h-10 rounded-xl border border-input bg-background px-3 text-sm"
                        placeholder="Ticari Unvan *"
                        value={billing.nameOrTitle}
                        onChange={(event) =>
                          setBilling((current) => ({
                            ...current,
                            nameOrTitle: event.target.value,
                          }))
                        }
                      />

                      <input
                        className="h-10 rounded-xl border border-input bg-background px-3 text-sm"
                        inputMode="numeric"
                        placeholder="T.C. Kimlik No"
                        value={billing.identityNumber}
                        onChange={(event) =>
                          setBilling((current) => ({
                            ...current,
                            identityNumber: event.target.value
                              .replace(/\D/g, "")
                              .slice(0, 11),
                          }))
                        }
                      />

                      <input
                        className="h-10 rounded-xl border border-input bg-background px-3 text-sm"
                        inputMode="numeric"
                        placeholder="Vergi Kimlik No"
                        value={billing.taxNumber}
                        onChange={(event) =>
                          setBilling((current) => ({
                            ...current,
                            taxNumber: event.target.value
                              .replace(/\D/g, "")
                              .slice(0, 10),
                          }))
                        }
                      />

                      <p className="text-xs text-muted-foreground sm:col-span-2">
                        T.C. Kimlik No veya Vergi Kimlik No bilgilerinden en az biri zorunludur.
                      </p>

                      <input
                        className="h-10 rounded-xl border border-input bg-background px-3 text-sm"
                        placeholder="Vergi Dairesi *"
                        value={billing.taxOffice}
                        onChange={(event) =>
                          setBilling((current) => ({
                            ...current,
                            taxOffice: event.target.value,
                          }))
                        }
                      />
                    </>
                  ) : billing.billingType === "corporate" ? (
                    <>
                      <input
                        className="h-10 rounded-xl border border-input bg-background px-3 text-sm"
                        placeholder="Ticari Unvan *"
                        value={billing.nameOrTitle}
                        onChange={(event) =>
                          setBilling((current) => ({
                            ...current,
                            nameOrTitle: event.target.value,
                          }))
                        }
                      />

                      <input
                        className="h-10 rounded-xl border border-input bg-background px-3 text-sm"
                        placeholder="Vergi Dairesi *"
                        value={billing.taxOffice}
                        onChange={(event) =>
                          setBilling((current) => ({
                            ...current,
                            taxOffice: event.target.value,
                          }))
                        }
                      />

                      <input
                        className="h-10 rounded-xl border border-input bg-background px-3 text-sm"
                        inputMode="numeric"
                        placeholder="Vergi Kimlik No *"
                        value={billing.taxNumber}
                        onChange={(event) =>
                          setBilling((current) => ({
                            ...current,
                            taxNumber: event.target.value
                              .replace(/\D/g, "")
                              .slice(0, 10),
                          }))
                        }
                      />
                    </>
                  ) : (
                    <>
                      <input
                        className="h-10 rounded-xl border border-input bg-background px-3 text-sm"
                        placeholder="Ad Soyad *"
                        value={billing.nameOrTitle}
                        onChange={(event) =>
                          setBilling((current) => ({
                            ...current,
                            nameOrTitle: event.target.value,
                          }))
                        }
                      />

                      <input
                        className="h-10 rounded-xl border border-input bg-background px-3 text-sm"
                        inputMode="numeric"
                        placeholder="T.C. Kimlik No *"
                        value={billing.identityNumber}
                        onChange={(event) =>
                          setBilling((current) => ({
                            ...current,
                            identityNumber: event.target.value
                              .replace(/\D/g, "")
                              .slice(0, 11),
                          }))
                        }
                      />
                    </>
                  )}

                  <input
                    className="h-10 rounded-xl border border-input bg-background px-3 text-sm"
                    type="email"
                    placeholder="E-posta *"
                    value={billing.email}
                    onChange={(event) => setBilling((current) => ({ ...current, email: event.target.value }))}
                  />
                  <input
                    className="h-10 rounded-xl border border-input bg-background px-3 text-sm"
                    type="tel"
                    placeholder="Telefon *"
                    value={billing.phone}
                    onChange={(event) => setBilling((current) => ({ ...current, phone: event.target.value }))}
                  />
                  <input
                    className="h-10 rounded-xl border border-input bg-background px-3 text-sm"
                    placeholder="İl *"
                    value={billing.city}
                    onChange={(event) => setBilling((current) => ({ ...current, city: event.target.value }))}
                  />
                  <input
                    className="h-10 rounded-xl border border-input bg-background px-3 text-sm"
                    placeholder="İlçe *"
                    value={billing.district}
                    onChange={(event) => setBilling((current) => ({ ...current, district: event.target.value }))}
                  />
                  <textarea
                    className="min-h-20 rounded-xl border border-input bg-background px-3 py-2 text-sm sm:col-span-2"
                    placeholder="Fatura adresi *"
                    value={billing.address}
                    onChange={(event) => setBilling((current) => ({ ...current, address: event.target.value }))}
                  />
                </div>

                {billingError ? (
                  <div className="mt-3 rounded-xl border border-red-200 bg-red-50 px-3 py-2 text-xs text-red-700">
                    {billingError}
                  </div>
                ) : null}

                <div className="mt-3 flex flex-col gap-2 sm:flex-row sm:items-center sm:justify-between">
                  <span className="text-xs text-muted-foreground">
                    {billingLoading
                      ? "Fatura bilgileri kontrol ediliyor..."
                      : billingSaved
                        ? "Fatura bilgileriniz başarıyla kaydedildi."
                        : "Üyelik işlemini tamamlamak için fatura bilgilerinizi kaydedin."}
                  </span>
                  <button
                    type="button"
                    onClick={() => void saveBillingInformation()}
                    disabled={billingSaving || billingLoading}
                    className="rounded-xl bg-slate-900 px-4 py-2 text-sm font-bold text-white transition hover:bg-slate-800 disabled:cursor-not-allowed disabled:opacity-60"
                  >
                    {billingSaving
                      ? "Kaydediliyor..."
                      : billingSaved
                        ? "Fatura Bilgilerini Güncelle"
                        : "Fatura Bilgilerini Kaydet"}
                  </button>
                </div>
              </div>
            ) : null}

            
            {!giftMode && !campaignPending && !campaignUnavailable ? (
            <div className="mt-3 border-t border-border pt-3">
              <label className="mb-1 block text-[13px] font-medium">
                Promosyon kodu
              </label>
              <div className="flex gap-2">
                <div className="relative flex-1">
                  <BadgePercent className="absolute left-3 top-1/2 size-4 -translate-y-1/2 text-muted-foreground" />
                  <input
                    value={promoCode}
                    disabled={!billingSaved || promoApplying || transferBusy || !!transferOrder}
                    onChange={(event) => {
                      setPromoCode(event.target.value.toUpperCase());
                      setPromoResult(null);
                      setPromoError("");
                      sessionStorage.removeItem("neyeihtiyacvar.appliedPromotion");
                    }}
                    className="h-10 w-full rounded-xl border border-input bg-background pl-9 pr-3 text-sm outline-none transition focus:ring-2 focus:ring-primary/15"
                    placeholder={billingSaved ? "Varsa promosyon kodunu gir" : "Önce fatura bilgilerini kaydet"}
                    maxLength={50}
                  />
                </div>
                <button
                  type="button"
                  onClick={() => void applyPromotionCode()}
                  disabled={promoApplying || !billingSaved || transferBusy || !!transferOrder || (isUpgradeMode && !upgradeQuote?.canUpgrade) || (isRenewalMode && (!renewalQuote?.canRenew || renewalLoading || !!renewalError))}
                  className="h-10 rounded-xl border border-border px-4 text-sm font-semibold transition hover:bg-muted disabled:cursor-not-allowed disabled:opacity-60"
                >
                  {promoApplying ? "Kontrol..." : "Uygula"}
                </button>
              </div>
              {promoError ? (
                <div className="mt-2 rounded-xl border border-red-200 bg-red-50 px-3 py-2 text-xs text-red-700">
                  {promoError}
                </div>
              ) : null}

              {promoResult ? (
                <>
                  <div className="mt-2 grid gap-3 rounded-xl border border-green-200 bg-green-50 px-3 py-3 text-green-800 sm:grid-cols-[1fr_auto] sm:items-center">
                    <div>
                      <div className="font-semibold">
                        {promoResult.code} uygulandı
                      </div>
                      <div className="mt-1 text-xs">
                        {isRenewalMode ? "Yenileme bedeli:" : isUpgradeMode ? "Yükseltme bedeli:" : "Birinci yıla özel paket fiyatı:"}{" "}
                        <span className="line-through">
                          {promoResult.originalPrice.toLocaleString("tr-TR")} TL
                        </span>
                      </div>
                      <div className="mt-1 text-xs font-semibold">
                        İndirim: -
                        {promoResult.discountAmount.toLocaleString("tr-TR")} TL
                      </div>
                    </div>

                    <div className="border-green-200 sm:border-l sm:pl-5 sm:text-right">
                      <div className="text-xs font-semibold text-green-800">
                        Ödenmesi gereken tutar (KDV dahil)
                      </div>
                      <div className="mt-1 text-3xl font-black leading-none text-green-800">
                        {promoResult.finalPrice.toLocaleString("tr-TR")} TL
                      </div>
                    </div>
                  </div>

                  {promoResult.finalPrice === 0 ? (
                    <div className="mt-2 rounded-xl border border-green-200 bg-green-50 px-3 py-2 text-xs font-medium text-green-800">
                      %100 indirim uygulandı. Ödeme adımı olmadan kayıt işlemini tamamlayabilirsiniz.
                    </div>
                  ) : null}
                </>
              ) : null}
            </div>
            ) : null}

            {isRenewalMode && (
              <div className="mt-4 rounded-2xl border border-orange-200 bg-orange-50/60 p-4">
                <h2 className="text-lg font-bold">Üyelik Yenileme Özeti</h2>

                {renewalLoading ? (
                  <p className="mt-3 text-sm">Yenileme bilgileri yükleniyor...</p>
                ) : renewalError ? (
                  <p role="alert" className="mt-3 text-sm text-red-700">
                    {renewalError}
                  </p>
                ) : renewalQuote?.hasScheduledRenewal ? (
                  <p className="mt-3 text-sm font-semibold text-green-700">
                    Üyeliğinizin sonraki dönemi zaten yenilenmiştir.
                  </p>
                ) : renewalQuote?.hasPendingOrder ? (
                  <p className="mt-3 text-sm">
                    Bekleyen ödeme siparişiniz bulunmaktadır.
                  </p>
                ) : renewalQuote?.canRenew ? (
                  <div className="mt-4 space-y-3 text-sm">
                    <div className="flex justify-between gap-3">
                      <span>Yenilenecek paket</span>
                      <strong>{renewalQuote.currentPlan.name}</strong>
                    </div>

                    <div className="flex justify-between gap-3">
                      <span>Hizmet hakkı</span>
                      <strong>{renewalQuote.renewal.serviceLimit}</strong>
                    </div>

                    <div className="flex justify-between gap-3">
                      <span>Yeni dönem başlangıcı</span>
                      <strong>{renewalQuote.renewal.isEarlyRenewal
                        ? new Date(renewalQuote.renewal.startsAtUtc).toLocaleDateString("tr-TR")
                        : "Ödeme onay tarihi"}</strong>
                    </div>

                    <div className="flex justify-between gap-3">
                      <span>Yeni dönem bitişi</span>
                      <strong>{renewalQuote.renewal.isEarlyRenewal
                        ? new Date(renewalQuote.renewal.expiresAtUtc).toLocaleDateString("tr-TR")
                        : "Onaydan 1 yıl sonra"}</strong>
                    </div>

                    <div className="flex justify-between gap-3">
                      <span>Normal yıllık fiyat</span>
                      <strong>{renewalQuote.renewal.annualPrice.toLocaleString("tr-TR")} TL</strong>
                    </div>

                    {renewalQuote.renewal.campaignDiscountPercent > 0 && (
                      <div className="flex justify-between gap-3 text-green-700">
                        <span>{renewalQuote.renewal.campaignName || "Kampanya"} (%{renewalQuote.renewal.campaignDiscountPercent})</span>
                        <strong>{renewalQuote.renewal.effectiveAnnualPrice.toLocaleString("tr-TR")} TL</strong>
                      </div>
                    )}

                    {promoResult && (
                      <div className="flex justify-between gap-3 text-green-700">
                        <span>Promosyon indirimi ({promoResult.code})</span>
                        <strong>-{promoResult.discountAmount.toLocaleString("tr-TR")} TL</strong>
                      </div>
                    )}

                    <div className="flex items-center justify-between gap-3 border-t border-orange-200 pt-3">
                      <div>
                        <strong>Ödenecek Toplam</strong>
                        <p className="text-xs text-muted-foreground">KDV dahil</p>
                      </div>
                      <strong className="text-2xl text-orange-600">
                        {(promoResult?.finalPrice ?? renewalQuote.renewal.effectiveAnnualPrice).toLocaleString("tr-TR")} TL
                      </strong>
                    </div>

                    <p className="text-xs text-muted-foreground">
                      Mevcut işletme bilgileriniz korunacaktır. Yeni dönem tarihleri ödeme onayında kesinleşecektir.
                    </p>
                  </div>
                ) : (
                  <p className="mt-3 text-sm text-red-700">
                    Üyelik yenileme şu anda kullanılamıyor.
                  </p>
                )}
              </div>
            )}

            {isUpgradeMode && (
              <div className="mt-4 rounded-2xl border border-orange-200 bg-orange-50/60 p-4">
                <h2 className="text-lg font-bold">Paket Yükseltme Özeti</h2>

                {upgradeLoading ? (
                  <p className="mt-3 text-sm">Paket bilgileri yükleniyor...</p>
                ) : upgradeError ? (
                  <p role="alert" className="mt-3 text-sm text-red-700">{upgradeError}</p>
                ) : upgradeQuote && selectedUpgrade ? (
                  <div className="mt-4 space-y-3 text-sm">
                    <div className="flex justify-between gap-3">
                      <span>Mevcut paket</span>
                      <strong>{upgradeQuote.currentPlan.name}</strong>
                    </div>
                    <div className="flex justify-between gap-3">
                      <span>Yeni paket</span>
                      <strong>{selectedUpgrade.name}</strong>
                    </div>
                    <div className="flex justify-between gap-3">
                      <span>Hizmet hakkı</span>
                      <strong>
                        {upgradeQuote.currentPlan.serviceLimit} → {selectedUpgrade.serviceLimit}
                      </strong>
                    </div>
                    <div className="flex justify-between gap-3">
                      <span>Üyelik dönemi</span>
                      <strong>
                        {selectedUpgrade.startsNewPeriod
                          ? "Yeni 12 ay"
                          : `${selectedUpgrade.remainingDays} gün`}
                      </strong>
                    </div>
                    <div className="flex justify-between gap-3">
                      <span>Yeni paketin yıllık bedeli</span>
                      <strong>{selectedUpgrade.annualPrice.toLocaleString("tr-TR", {
                        style: "currency", currency: "TRY"
                      })}</strong>
                    </div>
                    {selectedUpgrade.hasFuturePeriod && (
                      <div className="space-y-3 rounded-xl border border-orange-200 p-3">
                        <div className="flex justify-between gap-3">
                          <span>Mevcut dönem yükseltme farkı</span>
                          <strong>
                            {selectedUpgrade.currentPayableAmount?.toLocaleString("tr-TR", {
                              style: "currency", currency: "TRY"
                            })}
                          </strong>
                        </div>
                        <div className="flex justify-between gap-3">
                          <span>Sonraki dönem yükseltme farkı</span>
                          <strong>
                            {selectedUpgrade.futurePayableAmount?.toLocaleString("tr-TR", {
                              style: "currency", currency: "TRY"
                            })}
                          </strong>
                        </div>
                        <p className="text-xs text-muted-foreground">
                          Her iki üyelik döneminiz yeni pakete yükseltilecek.
                          Başlangıç ve bitiş tarihleri korunacaktır.
                        </p>
                      </div>
                    )}
                    {promoResult && (
                      <div className="flex justify-between gap-3 text-green-700">
                        <span>Promosyon indirimi ({promoResult.code})</span>
                        <strong>
                          -{promoResult.discountAmount.toLocaleString("tr-TR", {
                            style: "currency", currency: "TRY"
                          })}
                        </strong>
                      </div>
                    )}
                    <div className="flex items-center justify-between gap-3 border-t border-orange-200 pt-3">
                      <div>
                        <strong>Ödenecek Toplam</strong>
                        <p className="text-xs text-muted-foreground">KDV dahil</p>
                      </div>
                      <strong className="text-2xl text-orange-600">
                        {(promoResult?.finalPrice ?? selectedUpgrade.payableAmount).toLocaleString("tr-TR", {
                          style: "currency", currency: "TRY"
                        })}
                      </strong>
                    </div>
                    <p className="text-xs text-muted-foreground">
                      {selectedUpgrade.startsNewPeriod
                        ? "Yeni üyelik döneminiz ödeme onayından itibaren başlayacaktır."
                        : `Mevcut üyelik bitiş tarihiniz korunacaktır: ${new Date(upgradeQuote.expiresAtUtc).toLocaleDateString("tr-TR")}.`}
                    </p>
                    <p className="text-xs text-muted-foreground">
                      Mevcut işletme bilgileriniz korunacaktır.
                    </p>
                  </div>
                ) : (
                  <p role="alert" className="mt-3 text-sm text-red-700">
                    Seçilen paket yükseltme için uygun değil.
                  </p>
                )}
              </div>
            )}

            {!isExistingMembershipMode && livePlan && !plansLoading && !plansError && !giftMode && !campaignPending && !campaignUnavailable && billingSaved ? (
              <div className="mt-4 rounded-2xl border border-orange-200 bg-orange-50/60 p-4">
                <div className="text-sm font-black text-slate-950">
                  Sipariş Özeti
                </div>

                <div className="mt-3 space-y-2 text-sm">
                  <div className="flex justify-between gap-4">
                    <span className="text-muted-foreground">Paket</span>
                    <span className="text-right font-bold">
                      {livePlan.name}
                    </span>
                  </div>

                  <div className="flex justify-between gap-4">
                    <span className="text-muted-foreground">Üyelik dönemi</span>
                    <span className="font-bold">
                      12 ay
                    </span>
                  </div>

                  <>
                      <div className="flex justify-between gap-4">
                        <span className="text-muted-foreground">Normal yıllık fiyat</span>
                        <span className={livePlan.isCampaignActive ? "line-through text-muted-foreground" : "font-bold"}>
                          {livePlan.annualPrice.toLocaleString("tr-TR")} TL
                        </span>
                      </div>

                      {livePlan.isCampaignActive && (
                        <div className="flex justify-between gap-4 text-emerald-700">
                          <span>
                            {livePlan.campaignName} (%{livePlan.campaignDiscountPercent})
                          </span>
                          <span className="font-bold">
                            {livePlan.effectiveAnnualPrice.toLocaleString("tr-TR")} TL
                          </span>
                        </div>
                      )}

                      {promoResult ? (
                        <div className="flex justify-between gap-4">
                          <span className="text-muted-foreground">
                            Promosyon indirimi ({promoResult.code})
                          </span>
                          <span className="font-bold text-emerald-700">
                            -{promoResult.discountAmount.toLocaleString("tr-TR")} TL
                          </span>
                        </div>
                      ) : null}
                  </>
                  <div className="flex justify-between gap-4">
                    <span className="text-muted-foreground">Fatura</span>
                    <span className="max-w-[65%] text-right font-bold">
                      {billing.nameOrTitle}
                    </span>
                  </div>

                  <div className="flex items-end justify-between gap-4 border-t border-orange-200 pt-3">
                    <div>
                      <div className="font-black">Ödenecek Toplam</div>
                      <div className="text-[11px] text-muted-foreground">
                        KDV dahil nihai tutar
                      </div>
                    </div>
                    <div className="text-2xl font-black text-orange-600">
                      {(promoResult
                        ? promoResult.finalPrice
                        : livePlan.effectiveAnnualPrice
                      ).toLocaleString("tr-TR")} TL
                    </div>
                  </div>
                </div>
              </div>
            ) : null}

            {!isExistingMembershipMode && planCode === "kobi" && first500?.available ? (
              <div className="mt-4 overflow-hidden rounded-[22px] border-2 border-emerald-300 bg-gradient-to-br from-emerald-50 via-white to-teal-50 p-5 shadow-sm">
                <div className="flex items-center justify-between gap-3">
                  <span className="rounded-full bg-emerald-700 px-3 py-1 text-[11px] font-black text-white">
                    İLK 500 İŞLETMEYE ÖZEL
                  </span>
                  <BadgePercent className="size-7 text-emerald-700" />
                </div>

                <h2 className="mt-4 font-display text-xl font-black text-slate-950 sm:text-2xl">
                  İlk 1 Yıllık Paket Ödemeniz Bizden!
                </h2>

                <p className="mt-2 text-sm leading-6 text-slate-700">
                  Neye İhtiyaç Var ailesine katılan ilk işletmelerden biri olun.
                  KOBİ paketinizin ilk 12 ayını biz karşılıyoruz.
                </p>

                <div className="mt-4 flex flex-wrap items-end gap-3">
                  <span className="pb-1 text-lg font-semibold text-slate-500 line-through">
                    {first500.annualPrice?.toLocaleString("tr-TR")} TL
                  </span>
                  <span className="text-4xl font-black leading-none text-emerald-700">
                    0 TL
                  </span>
                  <span className="rounded-full border border-emerald-200 bg-white px-3 py-1 text-xs font-bold text-emerald-800">
                    12 AY HEDİYE
                  </span>
                </div>

                <div className="mt-3 flex items-center gap-2 text-xs font-semibold text-emerald-900">
                  <CheckCircle2 className="size-4 shrink-0" />
                  Kampanyada kalan kontenjan: {first500.remaining}
                </div>

                <button
                  type="button"
                  onClick={() => void completeFreeRegistration(true)}
                  disabled={
                    completingRegistration ||
                    transferLoading ||
                    transferBusy ||
                    !!transferOrder ||
                    promoApplying ||
                    plansLoading ||
                    !!plansError ||
                    !livePlan ||
                    !legalAccepted
                  }
                  className="mt-5 w-full rounded-xl bg-emerald-700 px-5 py-3 text-sm font-black text-white shadow-sm transition hover:bg-emerald-800 disabled:cursor-not-allowed disabled:opacity-50"
                >
                  {completingRegistration
                    ? "İşletme kaydınız tamamlanıyor..."
                    : "Hediyemi Kullan ve Devam Et"}
                </button>

                <p className="mt-2 text-center text-[11px] leading-5 text-slate-600">
                  Hediyenizi kullanmak için aşağıdaki üyelik sözleşmesini onaylayın.
                  Kontenjan, kayıt tamamlandığında kesinleşir.
                </p>
              </div>
            ) : null}

            {giftMode && !transferOrder && !completingRegistration ? (
              <div className="mt-5">
                <h2 className="mb-3 text-center font-display text-lg font-bold">
                  Daha fazla hizmet alanına mı ihtiyacınız var?
                </h2>

                <MembershipPlanCards
                  paymentMode
                  onSelect={(code) => {
                    if (code !== "avantaj" && code !== "profesyonel") return;
                    setLegalAccepted(false);
                    setPromoCode("");
                    setPromoResult(null);
                    setPromoError("");
                    changePlan(code);
                  }}
                />
              </div>
            ) : null}

            <div className="mt-4 rounded-xl border border-border bg-muted/30 p-4">
              <label className="flex cursor-pointer items-start gap-3">
                <input
                  type="checkbox"
                  checked={legalAccepted}
                  onChange={(event) => {
                    setLegalAccepted(event.target.checked);
                    if (event.target.checked) {
                      setPromoError("");
                    }
                  }}
                  className="mt-1 h-4 w-4 shrink-0 accent-orange-600"
                />
                <span className="text-sm leading-6 text-muted-foreground">
                  <button
                    type="button"
                    onClick={() =>
                      setLegalModalDocument(
                        getLegalDocument("ucretli-isletme-uyeligi") ?? null,
                      )
                    }
                    className="font-semibold text-foreground underline underline-offset-2"
                  >
                    Ücretli İşletme Üyeliği ve Dijital Vitrin Sözleşmesi
                  </button>
                  &apos;ni okudum ve kabul ediyorum.{" "}
                  <button
                    type="button"
                    onClick={() =>
                      setLegalModalDocument(
                        getLegalDocument("iptal-iade-politikasi") ?? null,
                      )
                    }
                    className="font-semibold text-foreground underline underline-offset-2"
                  >
                    İptal ve İade Politikası
                  </button>
                  &apos;nı inceledim.
                </span>
              </label>
            </div>

            {promoError && giftMode ? (
              <p role="alert" className="mt-3 rounded-xl border border-red-200 bg-red-50 p-3 text-sm text-red-700">{promoError}</p>
            ) : null}

            {!giftMode && !campaignPending && !campaignUnavailable ? (
            <div className="mt-3 flex items-center justify-between gap-3 border-t border-border pt-3">
              <button
                type="button"
                onClick={() => isExistingMembershipMode ? router.push("/panel/uyeligim") : router.back()}
                className="rounded-xl border border-border px-4 py-2 text-sm font-semibold transition hover:bg-muted"
              >
                Geri
              </button>

              {promoResult?.finalPrice === 0 ? (
                <button
                  type="button"
                  onClick={() => void completeFreeRegistration()}
                  disabled={
                    completingRegistration ||
                    transferLoading ||
                    transferBusy ||
                    !!transferOrder ||
                    promoApplying ||
                    plansLoading ||
                    !!plansError ||
                    !livePlan ||
                    !billingSaved ||
                    !legalAccepted
                  }
                  className="rounded-xl bg-orange-600 px-5 py-2 text-sm font-bold text-white transition hover:bg-orange-700 disabled:cursor-not-allowed disabled:opacity-60"
                >
                  {completingRegistration
                    ? "Tamamlanıyor..."
                    : "İşletme Kaydını Tamamla"}
                </button>
              ) : (
                <button
                  type="button"
                  onClick={() => void continueToPayment()}
                  disabled={
                    transferBusy ||
                    transferLoading ||
                    promoApplying ||
                    (!transferOrder && !isExistingMembershipMode && (
                      plansLoading ||
                      !!plansError ||
                      !livePlan
                    )) ||
                     (!transferOrder && isRenewalMode && (
                       renewalLoading ||
                       !renewalQuote?.canRenew ||
                       !!renewalError
                     )) ||
                    (isUpgradeMode && (
                      upgradeLoading ||
                      !selectedUpgrade ||
                      !upgradeQuote?.canUpgrade ||
                      !!upgradeError
                    )) ||
                    billingSaving ||
                    !billingSaved ||
                    !legalAccepted
                  }
                  className="rounded-xl bg-orange-600 px-5 py-2 text-sm font-bold text-white transition hover:bg-orange-700 disabled:cursor-not-allowed disabled:opacity-60"
                >
                  {transferBusy
                    ? "Hazırlanıyor..."
                    : billingSaving
                      ? "Kaydediliyor..."
                      : isRenewalMode ? "Yenileme Ödemesine Geç" : isUpgradeMode ? "Yükseltme Ödemesine Geç" : "Ödemeye Geç"}
                </button>
              )}
            </div>
            ) : null}
          </div>
        </div>
      </section>

      {!isExistingMembershipMode && !transferOrder && (plansLoading || plansError || !livePlan) && (
        <div role="status" className="section-shell py-3 text-sm text-red-700">
          {plansLoading
            ? "Güncel paket bilgileri yükleniyor..."
            : plansError || "Seçilen paket şu anda kullanılamıyor."}
        </div>
      )}

      {transferError && !transferOpen && (
        <div role="alert" className="section-shell py-3 text-sm text-red-700">
          {transferError}
        </div>
      )}

      {transferOrder && !transferOpen && (
        <div className="section-shell pb-6 text-center">
          <button
            type="button"
            onClick={() => setTransferOpen(true)}
            className="rounded-xl bg-orange-600 px-5 py-3 text-sm font-bold text-white"
          >
            Mevcut Ödeme Siparişimi Gör
          </button>
        </div>
      )}

      {transferOrder && transferOpen && (
        <div
          className="fixed inset-0 z-[110] flex items-center justify-center bg-slate-950/60 p-3"
          role="dialog"
          aria-modal="true"
          aria-labelledby="transfer-title"
        >
          <div className="max-h-[92dvh] w-full max-w-lg overflow-y-auto rounded-2xl bg-white p-5 shadow-2xl sm:p-6">
            <div className="flex items-center justify-between gap-3">
              <h2 id="transfer-title" className="font-display text-xl font-black">
                {transferExpired
                  ? "Ödeme Süreniz Doldu"
                  : "Havale / EFT ile Ödeme"}
              </h2>

              <button
                type="button"
                aria-label="Kapat"
                disabled={transferBusy}
                onClick={() => {
                  if (transferOrder.paymentStatus === "reported") {
                    router.replace("/");
                  } else {
                    setTransferOpen(false);
                  }
                }}
              >
                <X className="size-5" />
              </button>
            </div>

            {!transferExpired && (
            <div className="mt-4 rounded-xl bg-orange-50 p-4 text-center">
              <p className="text-sm text-slate-600">Ödenecek tutar</p>
              <p className="mt-1 text-3xl font-black text-orange-600">
                {transferOrder.finalAmount.toLocaleString("tr-TR", {
                  style: "currency",
                  currency: "TRY",
                })}
              </p>
            </div>

            )}

            {transferOrder.paymentStatus === "reported" ? (
              <div className="mt-4 rounded-xl border border-green-200 bg-green-50 p-4">
                <CheckCircle2 className="mb-2 size-7 text-green-600" />
                <h3 className="font-bold text-green-800">
                  Ödeme bildiriminiz alındı.
                </h3>
                <p className="mt-2 text-sm leading-6 text-green-800">
                  Ödemeniz banka hareketleri üzerinden kontrol edilecektir.
                  Neye İhtiyaç Var platformunu tercih ettiğiniz için teşekkür eder,
                  bol kazançlar dileriz.
                </p>
                <p className="mt-2 text-sm font-semibold">
                  Durum: Banka kontrolü bekleniyor.
                </p>

                <button
                  type="button"
                  onClick={() => router.replace("/")}
                  className="mt-4 w-full rounded-xl bg-orange-600 px-5 py-3 text-sm font-bold text-white transition hover:bg-orange-700"
                >
                  Ana Sayfaya Dön
                </button>
              </div>
            ) : transferExpired ? (
              <div className="mt-4 rounded-xl border border-red-200 bg-red-50 p-4">
                <h3 className="font-bold text-red-800">
                  Ödeme süreniz sona erdi.
                </h3>

                <p className="mt-2 text-sm leading-6 text-red-800">
                  72 saat içerisinde ödeme bildiriminiz alınmadığından
                  üyelik siparişinizin ödeme süresi sona ermiştir.
                  Lütfen bu sipariş için yeni bir ödeme yapmayınız.
                </p>

                <p className="mt-3 text-sm leading-6 text-slate-700">
                  Daha önce ödeme yaptıysanız ancak bildirimde
                  bulunamadıysanız destek ekibimizle iletişime geçiniz.
                </p>

                <button
                  type="button"
                  disabled={transferBusy}
                  onClick={() => window.location.reload()}
                  className="mt-4 w-full rounded-xl bg-orange-600 px-5 py-3 text-sm font-bold text-white disabled:opacity-60"
                >
                  Sipariş Durumunu Yenile
                </button>

                <button
                  type="button"
                  disabled={transferBusy}
                  onClick={() => router.push("/iletisim")}
                  className="mt-2 w-full rounded-xl border border-slate-300 bg-white px-5 py-3 text-sm font-bold text-slate-700 disabled:opacity-60"
                >
                  Destek Ekibine Ulaş
                </button>
              </div>
            ) : (
              <>
                <div className="mt-4 divide-y divide-slate-200 rounded-xl border border-slate-200 px-3">
                  {([
                    ["Banka adı", transferOrder.bankAccount.bankName],
                    ["Hesap sahibi", transferOrder.bankAccount.accountHolder],
                    ["IBAN", transferOrder.bankAccount.iban],
                    ["Havale / EFT açıklaması", transferOrder.bankAccount.description],
                  ]).map(([label, value]) => (
                    <div key={label} className="flex items-center justify-between gap-3 py-3">
                      <div className="min-w-0">
                        <p className="text-xs text-slate-500">{label}</p>
                        <p className="break-all text-sm font-bold">{value}</p>
                      </div>
                      <button
                        type="button"
                        onClick={() => void copyTransferValue(value)}
                        className="shrink-0 rounded-lg border border-slate-200 px-2 py-1 text-xs font-semibold"
                      >
                        Kopyala
                      </button>
                    </div>
                  ))}
                </div>

                <p role="status" className="mt-1 text-xs text-green-700">
                  {copyMessage}
                </p>

                <div className="mt-4 rounded-xl border border-orange-200 bg-orange-50 p-3 text-sm leading-6 text-orange-900">
                  Havale/EFT yaparken açıklama alanına yukarıda belirtilen
                  işletme adını mutlaka yazınız.
                </div>

                <p className="mt-3 text-sm text-slate-600">
                  Ödeme süresi: 72 saat.
                </p>

                {transferOrder.expiresAtUtc && (
                  <p className="mt-1 text-xs text-slate-500">
                    Son ödeme zamanı: {new Date(
                      transferOrder.expiresAtUtc
                    ).toLocaleString("tr-TR")}
                  </p>
                )}

                <button
                  type="button"
                  disabled={transferBusy ||
                    transferOrder.paymentStatus !== "awaiting_transfer"}
                  onClick={() => void reportTransferPayment()}
                  className="mt-5 w-full rounded-xl bg-orange-600 px-5 py-3 text-sm font-bold text-white disabled:opacity-60"
                >
                  {transferBusy ? "Gönderiliyor..." : "Ödemeyi Yaptım"}
                </button>

                <p className="mt-2 text-center text-xs text-slate-500">
                  Ödemeniz banka hareketleri kontrol edildikten sonra onaylanacaktır.
                </p>
              </>
            )}

            {transferError && (
              <p role="alert" className="mt-3 text-sm text-red-700">
                {transferError}
              </p>
            )}
          </div>
        </div>
      )}

      {paymentMessage ? (
        <div
          className="fixed inset-0 z-[110] flex items-center justify-center bg-slate-950/60 p-4"
          role="dialog"
          aria-modal="true"
          aria-labelledby="payment-info-title"
          onMouseDown={(event) => {
            if (event.target === event.currentTarget) {
              setPaymentMessage("");
            }
          }}
        >
          <div className="w-full max-w-md rounded-2xl bg-white p-6 shadow-2xl">
            <div className="mx-auto grid size-12 place-items-center rounded-full bg-orange-50 text-2xl">
              🔒
            </div>

            <h2
              id="payment-info-title"
              className="mt-4 text-center font-display text-xl font-black text-slate-950"
            >
              Ödeme Altyapımız Hazırlanıyor
            </h2>

            <p className="mt-3 text-center text-sm leading-6 text-slate-600">
              {paymentMessage}
            </p>

            <div className="mt-6 flex justify-center">
              <button
                type="button"
                onClick={() => setPaymentMessage("")}
                className="min-w-32 rounded-xl bg-orange-600 px-5 py-2.5 text-sm font-bold text-white transition hover:bg-orange-700"
              >
                Tamam
              </button>
            </div>
          </div>
        </div>
      ) : null}

      {legalModalDocument ? (
        <div
          className="fixed inset-0 z-[100] flex items-center justify-center bg-slate-950/60 p-3 sm:p-6"
          role="dialog"
          aria-modal="true"
          aria-labelledby="legal-modal-title"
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
                  id="legal-modal-title"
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
                className="grid size-10 shrink-0 place-items-center rounded-full border border-slate-200 text-slate-600 transition hover:bg-slate-100"
                aria-label="Sözleşmeyi kapat"
              >
                <X className="size-5" />
              </button>
            </div>

            <div className="overflow-y-auto px-5 py-5 sm:px-7 sm:py-6">
              <div className="space-y-7">
                {legalModalDocument.sections.map((section) => (
                  <section key={section.title}>
                    <h3 className="font-display text-base font-bold text-slate-950 sm:text-lg">
                      {section.title}
                    </h3>

                    <div className="mt-2 space-y-3 text-sm leading-7 text-slate-700">
                      {section.paragraphs.map((paragraph) => (
                        <p key={paragraph}>{paragraph}</p>
                      ))}
                    </div>
                  </section>
                ))}
              </div>
            </div>

            <div className="flex items-center justify-between gap-3 border-t border-slate-200 bg-slate-50 px-5 py-4 sm:px-6">
              <span className="text-xs text-slate-500">
                Metni okuduktan sonra onay kutusunu ayrıca işaretleyin.
              </span>

              <button
                type="button"
                onClick={() => setLegalModalDocument(null)}
                className="shrink-0 rounded-xl bg-orange-600 px-5 py-2.5 text-sm font-bold text-white transition hover:bg-orange-700"
              >
                Okudum, Kapat
              </button>
            </div>
          </div>
        </div>
      ) : null}
    </SiteLayout>
  );
}

export default function MembershipPaymentPage() {
  return (
    <Suspense>
      <MembershipPaymentContent />
    </Suspense>
  );
}