"use client";

import { useEffect, useMemo, useRef, useState, useSyncExternalStore } from "react";
import { useParams, useRouter } from "next/navigation";
import { getStoredUser } from "@/lib/auth";
import dynamic from "next/dynamic";
import Link from "next/link";
import {
  Building2, ChevronLeft, ChevronRight, Clock3, ExternalLink, Heart,
  Image as ImageIcon, MapPin, MessageCircle, Navigation, Phone,
  Share2, Star, X
} from "lucide-react";

import { SiteLayout } from "@/components/site/SiteLayout";
import { apiBaseUrl } from "@/lib/api";
import { getAccessToken } from "@/lib/auth";
import { trackPlatformAnalytics } from "@/lib/platform-analytics";
import { trackProviderInteraction } from "@/lib/provider-interactions";

const EditableMap = dynamic(
  () => import("@/components/location/BusinessLocationMap"),
  { ssr: false },
);

const DetailMap = dynamic(
  () => import("@/components/location/ProviderDetailMap"),
  { ssr: false },
);

export type Provider = {
  id: string;
  slug: string;
  businessName: string;
  shortDescription?: string | null;
  description?: string | null;
  categoryName?: string;
  categorySlug?: string;
  serviceSlug?: string;
  additionalServices?: string[];
  citySlug?: string;
  districtSlug?: string;
  publicPhone?: string | null;
  publicWhatsapp?: string | null;
  publicAddress?: string | null;
  workingHours?: string | null;
  emergencyService?: boolean;
  onsiteService?: boolean;
  latitude?: number | null;
  longitude?: number | null;
  favoriteCount?: number;
  rating?: number;
  reviewCount?: number;
};

export type GalleryPhoto = {
  index: number;
  imageUrl: string;
  isCover?: boolean;
};

type ProviderReview = {
  id: string;
  rating: number;
  comment?: string | null;
  reviewerName?: string | null;
  createdAtUtc: string;
};

type ReviewSummary = {
  providerId: string;
  providerSlug: string;
  averageRating: number;
  reviewCount: number;
  reviews: ProviderReview[];
};

type NearbyProvider = {
  id: string;
  slug: string;
  businessName: string;
  shortDescription?: string | null;
  categoryName?: string;
  categorySlug?: string;
  serviceSlug?: string;
  citySlug?: string;
  districtSlug?: string;
  latitude?: number | null;
  longitude?: number | null;
  publicationStatus?: string;
  distanceKm?: number | null;
};

const label = (value?: string) =>
  value
    ? value
        .replaceAll("-", " ")
        .replace(/\b\w/g, (char) => char.toLocaleUpperCase("tr-TR"))
    : "-";

const digits = (value?: string | null) => value?.replace(/\D/g, "") ?? "";

function distanceKm(
  lat1: number,
  lon1: number,
  lat2: number,
  lon2: number,
) {
  const earthRadiusKm = 6371;
  const toRadians = (value: number) => (value * Math.PI) / 180;

  const dLat = toRadians(lat2 - lat1);
  const dLon = toRadians(lon2 - lon1);

  const a =
    Math.sin(dLat / 2) ** 2 +
    Math.cos(toRadians(lat1)) *
      Math.cos(toRadians(lat2)) *
      Math.sin(dLon / 2) ** 2;

  return earthRadiusKm * 2 * Math.atan2(Math.sqrt(a), Math.sqrt(1 - a));
}

function absoluteImageUrl(url: string) {
  if (/^https?:\/\//i.test(url)) return url;
  return `${apiBaseUrl}${url.startsWith("/") ? url : `/${url}`}`;
}

type ProviderProfileViewProps = {
  initialProvider?: Provider;
  providerOverride?: Provider | null;
  galleryOverride?: GalleryPhoto[];
  forceAuthenticated?: boolean;
  embedded?: boolean;
  allowLocationEdit?: boolean;
  onLocationSaved?: (latitude: number, longitude: number) => void;
};

function subscribeAuthSnapshot(refresh: () => void) {
  window.addEventListener("auth-changed", refresh);
  window.addEventListener("storage", refresh);
  window.addEventListener("focus", refresh);
  return () => {
    window.removeEventListener("auth-changed", refresh);
    window.removeEventListener("storage", refresh);
    window.removeEventListener("focus", refresh);
  };
}

const getAuthSnapshot = () => Boolean(getAccessToken());
const getServerAuthSnapshot = () => false;

export default function ProviderProfileView({
  initialProvider,
  providerOverride,
  galleryOverride,
  forceAuthenticated = false,
  embedded = false,
  allowLocationEdit = false,
  onLocationSaved,
}: ProviderProfileViewProps) {
  const params = useParams<{ slug?: string }>();
  const router = useRouter();
  const slug = providerOverride?.slug ?? params.slug ?? "";

  const [authVersion, setAuthVersion] = useState(0);
  const authenticated = useSyncExternalStore(subscribeAuthSnapshot, getAuthSnapshot, getServerAuthSnapshot);
  const [editingLocation, setEditingLocation] = useState(false);
  const [locationLatitude, setLocationLatitude] = useState<number | null>(null);
  const [locationLongitude, setLocationLongitude] = useState<number | null>(null);
  const [savingLocation, setSavingLocation] = useState(false);
  const [locationError, setLocationError] = useState("");
  const [locationSuccess, setLocationSuccess] = useState("");

  async function saveOwnLocation() {
    if (!provider || locationLatitude === null || locationLongitude === null) {
      setLocationError("Haritadan konum seçin.");
      return;
    }

    const token = getAccessToken();
    const user = getStoredUser();
    if (!token || !user ||
        (user.role !== "provider" && user.role !== "admin")) {
      setLocationError("İşlem için işletme hesabıyla giriş yapın.");
      return;
    }

    if (!provider.citySlug || !provider.districtSlug) {
      setLocationError("İşletmenin il ve ilçe bilgileri eksik.");
      return;
    }

    setSavingLocation(true);
    setLocationError("");
    setLocationSuccess("");

    try {
      const response = await fetch(
        `${apiBaseUrl}/api/provider-panel/me/location`,
        {
          method: "PUT",
          headers: {
            Authorization: `Bearer ${token}`,
            "Content-Type": "application/json",
          },
          body: JSON.stringify({
            citySlug: provider.citySlug,
            districtSlug: provider.districtSlug,
            publicAddress: provider.publicAddress ?? null,
            latitude: locationLatitude,
            longitude: locationLongitude,
          }),
        }
      );

      if (!response.ok) {
        const data = await response.json().catch(() => null);
        throw new Error(data?.message ?? "Konum kaydedilemedi.");
      }

      onLocationSaved?.(locationLatitude, locationLongitude);
      setEditingLocation(false);
      setLocationSuccess("Konum başarıyla kaydedildi.");
    } catch (error) {
      setLocationError(
        error instanceof Error ? error.message : "Konum kaydedilemedi."
      );
    } finally {
      setSavingLocation(false);
    }
  }

  useEffect(() => {
    const refresh = () => setAuthVersion((v) => v + 1);
    window.addEventListener("auth-changed", refresh);
    window.addEventListener("focus", refresh);
    return () => {
      window.removeEventListener("auth-changed", refresh);
      window.removeEventListener("focus", refresh);
    };
  }, []);

  const [loadedProvider, setLoadedProvider] = useState<Provider | null>(initialProvider ?? null);
  const [loadedGallery, setLoadedGallery] = useState<GalleryPhoto[]>([]);
  const [loading, setLoading] = useState(!providerOverride && !initialProvider);

  const provider = providerOverride ?? loadedProvider;
  const gallery = useMemo(
    () =>
      providerOverride
        ? (galleryOverride ?? [])
        : loadedGallery,
    [providerOverride, galleryOverride, loadedGallery],
  );
  const [photo, setPhoto] = useState(0);
  const [lightbox, setLightbox] = useState(false);
  const [aboutExpandedId, setAboutExpandedId] = useState<string | null>(null);
  const [aboutOverflow, setAboutOverflow] = useState(false);
  const aboutRef = useRef<HTMLParagraphElement>(null);
  const aboutExpanded = aboutExpandedId === provider?.id;

  useEffect(() => {
    const element = aboutRef.current;
    if (!element) return;

    const measure = () => {
      const previousDisplay = element.style.display;
      const previousClamp = element.style.webkitLineClamp;
      const previousOverflow = element.style.overflow;

      element.style.display = "block";
      element.style.webkitLineClamp = "unset";
      element.style.overflow = "visible";

      const lineHeight = Number.parseFloat(
        window.getComputedStyle(element).lineHeight
      );
      const overflows = Number.isFinite(lineHeight)
        ? element.scrollHeight > lineHeight * 4 + 1
        : false;

      element.style.display = previousDisplay;
      element.style.webkitLineClamp = previousClamp;
      element.style.overflow = previousOverflow;

      setAboutOverflow(overflows);
    };

    measure();

    const observer = new ResizeObserver(measure);
    observer.observe(element);
    return () => observer.disconnect();
  }, [provider?.id, provider?.description]);
  const [activeTab, setActiveTab] = useState<"about" | "photos" | "location" | "reviews">("about");
  const tabListRef = useRef<HTMLDivElement>(null);

  function selectTab(tab: typeof activeTab, element: HTMLButtonElement) {
    setActiveTab(tab);

    const container = tabListRef.current;
    if (!container || window.innerWidth >= 640) return;

    const containerRect = container.getBoundingClientRect();
    const elementRect = element.getBoundingClientRect();

    const target =
      container.scrollLeft +
      elementRect.left +
      elementRect.width / 2 -
      containerRect.left -
      containerRect.width / 2;

    container.scrollTo({
      left: target,
      behavior: "smooth",
    });
  }
  const [favorite, setFavorite] = useState(false);
  const [startingMessage, setStartingMessage] = useState(false);
  const [messageError, setMessageError] = useState("");
  const [reviewSummary, setReviewSummary] = useState<ReviewSummary | null>(null);
  const [nearbyProviders, setNearbyProviders] = useState<NearbyProvider[]>([]);
  const [nearbyLoading, setNearbyLoading] = useState(false);

  useEffect(() => {
    if (providerOverride) return;

    let active = true;

    async function load() {
      if (!initialProvider) setLoading(true);
      try {
        const token = getAccessToken();
        const response = await fetch(
          `${apiBaseUrl}/api/providers/${encodeURIComponent(slug)}`,
          {
            cache: "no-store",
            headers: token
              ? { Authorization: `Bearer ${token}` }
              : undefined,
          },
        );

        if (!response.ok) {
          if (active) setLoadedProvider(null);
          return;
        }

        const data = (await response.json()) as Provider;
        if (!active) return;
        setLoadedProvider(data);

        if (data.id) {
          const galleryResponse = await fetch(
            `${apiBaseUrl}/api/providers/${data.id}/images`,
            { cache: "no-store" },
          );

          if (galleryResponse.ok) {
            const items = (await galleryResponse.json()) as GalleryPhoto[];
            if (active && Array.isArray(items)) setLoadedGallery(items);
          }
        }
      } finally {
        if (active) setLoading(false);
      }
    }

    void load();
    return () => {
      active = false;
    };
  }, [slug, providerOverride, galleryOverride, authVersion, initialProvider]);

  useEffect(() => {
    if (!slug) return;

    let active = true;

    async function loadReviews() {
      try {
        const response = await fetch(
          `${apiBaseUrl}/api/providers/${encodeURIComponent(slug)}/reviews`,
          { cache: "no-store" },
        );

        if (!response.ok) {
          if (active) setReviewSummary(null);
          return;
        }

        const data = (await response.json()) as ReviewSummary;
        if (active) setReviewSummary(data);
      } catch {
        if (active) setReviewSummary(null);
      }
    }

    void loadReviews();

    return () => {
      active = false;
    };
  }, [slug]);

  useEffect(() => {
    let active = true;

    async function loadNearbyProviders() {
      if (
        !provider ||
        provider.latitude == null ||
        provider.longitude == null ||
        !Number.isFinite(provider.latitude) ||
        !Number.isFinite(provider.longitude)
      ) {
        setNearbyProviders([]);
        return;
      }

      setNearbyLoading(true);

      try {
        const response = await fetch(`${apiBaseUrl}/api/providers`, {
          cache: "no-store",
        });

        if (!response.ok) {
          if (active) setNearbyProviders([]);
          return;
        }

        const data = (await response.json()) as NearbyProvider[];

        if (!Array.isArray(data)) {
          if (active) setNearbyProviders([]);
          return;
        }

        const currentLat = provider.latitude;
        const currentLon = provider.longitude;

        const candidates = data
          .filter(
            (item) =>
              item.id !== provider.id &&
              item.publicationStatus === "published" &&
              item.latitude != null &&
              item.longitude != null &&
              Number.isFinite(item.latitude) &&
              Number.isFinite(item.longitude),
          )
          .map((item) => ({
            ...item,
            distanceKm: distanceKm(
              currentLat,
              currentLon,
              item.latitude as number,
              item.longitude as number,
            ),
          }))
          .sort((a, b) => {
            const aSameDistrict =
              a.citySlug === provider.citySlug &&
              a.districtSlug === provider.districtSlug;
            const bSameDistrict =
              b.citySlug === provider.citySlug &&
              b.districtSlug === provider.districtSlug;

            if (aSameDistrict !== bSameDistrict) {
              return aSameDistrict ? -1 : 1;
            }

            return (a.distanceKm ?? Number.MAX_VALUE) -
              (b.distanceKm ?? Number.MAX_VALUE);
          })
          .slice(0, 3);

        if (active) setNearbyProviders(candidates);
      } catch {
        if (active) setNearbyProviders([]);
      } finally {
        if (active) setNearbyLoading(false);
      }
    }

    void loadNearbyProviders();

    return () => {
      active = false;
    };
  }, [provider]);

  const photos = useMemo(() => {
    const ordered = [...gallery].sort((a, b) => {
      if (a.isCover && !b.isCover) return -1;
      if (!a.isCover && b.isCover) return 1;
      return a.index - b.index;
    });
    return ordered.slice(0, 5).map((item) => absoluteImageUrl(item.imageUrl));
  }, [gallery]);

  const currentPhoto = photos.length > 0 ? Math.min(photo, photos.length - 1) : 0;

  const isAuthenticated =
    forceAuthenticated || authenticated;
  const phone = isAuthenticated ? digits(provider?.publicPhone) : "";
  const whatsapp = isAuthenticated
    ? digits(provider?.publicWhatsapp || provider?.publicPhone)
    : "";

  function requireAuthForContact() {
    const returnUrl = `/isletme/${slug}?contact=1`;
    router.push(`/giris?returnUrl=${encodeURIComponent(returnUrl)}`);
  }

  async function startMessaging() {
    if (!provider || startingMessage) return;

    const token = getAccessToken();

    if (!token) {
      const returnUrl = `/isletme/${provider.slug}?message=1`;
      router.push(`/giris?returnUrl=${encodeURIComponent(returnUrl)}`);
      return;
    }

    setStartingMessage(true);
    setMessageError("");

    try {
      const response = await fetch(
        `${apiBaseUrl}/api/messages/conversations`,
        {
          method: "POST",
          headers: {
            Authorization: `Bearer ${token}`,
            "Content-Type": "application/json",
          },
          body: JSON.stringify({
            providerSlug: provider.slug,
          }),
        },
      );

      if (!response.ok) {
        const payload = (await response.json().catch(() => null)) as
          | { message?: string }
          | null;

        throw new Error(
          payload?.message ?? "Mesajlaşma başlatılamadı.",
        );
      }

      const conversation = (await response.json()) as {
        id: string;
      };

      router.push(
        `/mesajlarim?conversation=${encodeURIComponent(conversation.id)}`,
      );
    } catch (error) {
      setMessageError(
        error instanceof Error
          ? error.message
          : "Mesajlaşma başlatılamadı.",
      );
    } finally {
      setStartingMessage(false);
    }
  }
  const hasMap =
    provider?.latitude != null &&
    provider?.longitude != null &&
    Number.isFinite(provider.latitude) &&
    Number.isFinite(provider.longitude);

  const next = () => {
    if (photos.length) setPhoto((current) => (current + 1) % photos.length);
  };

  const prev = () => {
    if (photos.length) {
      setPhoto((current) => (current - 1 + photos.length) % photos.length);
    }
  };

  async function share() {
    const data = {
      title: provider?.businessName ?? "İşletme",
      url: location.href,
    };
    if (navigator.share) await navigator.share(data);
    else await navigator.clipboard.writeText(location.href);
  }

  if (loading && !providerOverride) {
    return (
      <SiteLayout>
        <main className="mx-auto max-w-7xl p-6">
          <div className="h-[620px] animate-pulse rounded-3xl bg-slate-100" />
        </main>
      </SiteLayout>
    );
  }

  if (!provider) {
    return (
      <SiteLayout>
        <main className="mx-auto max-w-7xl p-10 text-center">
          <h1 className="text-2xl font-bold">İşletme bulunamadı</h1>
        </main>
      </SiteLayout>
    );
  }

  const content = (
    <main className="min-h-screen bg-white text-slate-900">
        <section className="border-b bg-white">
          <div className="mx-auto grid max-w-7xl gap-5 px-4 py-5 lg:grid-cols-[340px_1fr_300px]">
            <div className="relative h-[245px] overflow-hidden rounded-2xl bg-slate-100">
              {photos.length ? (
                <img
                  onClick={() => setLightbox(true)}
                  src={photos[currentPhoto]}
                  alt={provider.businessName}
                  className="h-full w-full cursor-zoom-in object-cover"
                />
              ) : (
                <div className="flex h-full items-center justify-center text-slate-400">
                  <ImageIcon size={46} />
                </div>
              )}

              {photos.length > 1 && (
                <>
                  <button
                    type="button"
                    aria-label="Önceki fotoğraf"
                    onClick={prev}
                    className="absolute left-3 top-1/2 -translate-y-1/2 rounded-full bg-black/65 p-2 text-white"
                  >
                    <ChevronLeft />
                  </button>
                  <button
                    type="button"
                    aria-label="Sonraki fotoğraf"
                    onClick={next}
                    className="absolute right-3 top-1/2 -translate-y-1/2 rounded-full bg-black/65 p-2 text-white"
                  >
                    <ChevronRight />
                  </button>
                </>
              )}

              {!!photos.length && (
                <span className="absolute bottom-3 right-3 rounded-lg bg-black/70 px-2 py-1 text-xs font-bold text-white">
                  {currentPhoto + 1}/{photos.length}
                </span>
              )}
            </div>

            <div className="py-1">
              <h1 className="text-3xl font-black">{provider.businessName}</h1>
              <p className="mt-1 font-semibold text-slate-600">
                {provider.categoryName ?? ""}
              </p>
              <div className="mt-3 flex items-center gap-2">
                <Star className="fill-amber-400 text-amber-400" size={20} />
                <b>
                  {(reviewSummary?.reviewCount ?? 0) > 0
                    ? reviewSummary!.averageRating.toLocaleString("tr-TR", {
                        minimumFractionDigits: 1,
                        maximumFractionDigits: 1,
                      })
                    : "Yeni"}
                </b>
                <a
                  href="#degerlendirmeler"
                  className="text-sm font-medium text-slate-500 underline-offset-4 transition hover:text-emerald-700 hover:underline"
                >
                  ({reviewSummary?.reviewCount ?? 0} değerlendirme)
                </a>
              </div>
              <div className="mt-4 flex items-center gap-3">
                <span className="rounded-full bg-emerald-100 px-4 py-1.5 text-sm font-bold text-emerald-700">
                  Açık
                </span>
                {provider.workingHours && (
                  <span className="flex items-center gap-1 text-sm text-slate-600">
                    <Clock3 size={16} />
                    {provider.workingHours}
                  </span>
                )}
                {provider.emergencyService && (
                  <span className="inline-flex items-center gap-1 rounded-full bg-orange-100 px-3 py-1.5 text-sm font-semibold text-orange-700">
                    <Clock3 size={15} />
                    7/24 Hizmet
                  </span>
                )}
                {provider.onsiteService && (
                  <span className="inline-flex items-center gap-1 rounded-full bg-blue-100 px-3 py-1.5 text-sm font-semibold text-blue-700">
                    <MapPin size={15} />
                    Yerinde Hizmet
                  </span>
                )}
              </div>
              {provider.shortDescription ? (
                <p className="mt-3 max-w-2xl leading-6 text-slate-600">
                  {provider.shortDescription}
                </p>
              ) : null}
            </div>

            <div className="space-y-3">
              <div className="grid grid-cols-2 gap-2">
                <button
                  type="button"
                  onClick={() => setFavorite((value) => !value)}
                  className="flex items-center justify-center gap-2 rounded-xl border bg-white px-3 py-3 font-semibold"
                >
                  <Heart
                    className={
                      favorite ? "fill-red-500 text-red-500" : "text-red-500"
                    }
                    size={19}
                  />
                  Favorilere Ekle
                </button>
                <button
                  type="button"
                  onClick={() => void share()}
                  className="flex items-center justify-center gap-2 rounded-xl border bg-white px-3 py-3 font-semibold"
                >
                  <Share2 size={18} />
                  Paylaş
                </button>
              </div>

              {!isAuthenticated ? (
                <button
                  type="button"
                  onClick={requireAuthForContact}
                  className="flex w-full items-center justify-center gap-2 rounded-xl bg-orange-500 px-4 py-3.5 font-bold text-white"
                >
                  <Phone size={19} />
                  İletişim İçin Giriş Yap
                </button>
              ) : (
                <>
                  {phone && (
                    <a
                      href={`tel:+${phone}`}
                      onClick={() => {
                        trackPlatformAnalytics({
                          eventType: "phone_click",
                          providerSlug: provider.slug,
                          source: "profile",
                        });
                        void trackProviderInteraction({
                          providerSlug: provider.slug,
                          channel: "phone",
                          source: "profile",
                        });
                      }}
                      className="flex items-center justify-center gap-2 rounded-xl bg-orange-500 px-4 py-3.5 font-bold text-white"
                    >
                      <Phone size={19} />
                      {provider.publicPhone}
                    </a>
                  )}
                  {whatsapp && (
                    <a
                      target="_blank"
                      rel="noreferrer"
                      href={`https://wa.me/${whatsapp}`}
                      onClick={() => {
                        trackPlatformAnalytics({
                          eventType: "whatsapp_click",
                          providerSlug: provider.slug,
                          source: "profile",
                        });
                        void trackProviderInteraction({
                          providerSlug: provider.slug,
                          channel: "whatsapp",
                          source: "profile",
                        });
                      }}
                      className="flex items-center justify-center gap-2 rounded-xl bg-green-600 px-4 py-3.5 font-bold text-white"
                    >
                      <MessageCircle size={20} />
                      WhatsApp&apos;tan Yaz
                    </a>
                  )}

                  <button
                    type="button"
                    onClick={() => void startMessaging()}
                    disabled={startingMessage}
                    className="flex w-full items-center justify-center gap-2 rounded-xl border-2 border-orange-500 bg-white px-4 py-3.5 font-bold text-orange-600 transition hover:bg-orange-50 disabled:cursor-not-allowed disabled:opacity-60"
                  >
                    <MessageCircle size={20} />
                    {startingMessage
                      ? "Mesajlaşma Açılıyor..."
                      : "Mesaj Gönder"}
                  </button>

                  {messageError && (
                    <p className="text-center text-sm font-medium text-red-600">
                      {messageError}
                    </p>
                  )}
                </>
              )}
            </div>
          </div>
        </section>

        <div className="mx-auto max-w-7xl space-y-4 bg-white px-4 py-5">
          <div className="bg-transparent">
          <div ref={tabListRef} role="tablist" aria-label="İşletme bilgileri" className="relative z-10 flex flex-nowrap items-end justify-start gap-0 overflow-x-auto overflow-y-hidden bg-transparent px-0 pt-0 before:shrink-0 before:basis-[45%] before:content-[''] after:shrink-0 after:basis-[45%] after:content-[''] sm:before:hidden sm:after:hidden">
            {([
              ["about", "Hakkımızda", Building2],
              ["photos", "Fotoğraf Galerisi", ImageIcon],
              ["location", "Konum", MapPin],
              ["reviews", "Değerlendirmeler", Star],
            ] as const).filter(([key]) => key !== "location" || isAuthenticated).map(([key, title, Icon]) => (
              <button
                key={key}
                type="button"
                role="tab"
                aria-selected={activeTab === key}
                onClick={(event) => selectTab(key, event.currentTarget)}
                className={`relative -mb-[2px] flex shrink-0 items-center gap-1 whitespace-nowrap border-2 border-black px-2.5 py-2.5 text-xs font-bold transition sm:gap-2 sm:px-4 sm:py-3 sm:text-sm ${
                  activeTab === key
                    ? "rounded-t-md border-b-[#F8FAFC] bg-[#F8FAFC] text-orange-600"
                    : "rounded-t-md bg-white text-slate-600 hover:text-orange-600"
                }`}
              >
                <Icon size={17} />
                {title}
              </button>
            ))}
          </div>

          {isAuthenticated && activeTab === "location" ? (
            <section
              id="konum"
              className="relative scroll-mt-20 min-h-[430px] overflow-hidden rounded-b-md rounded-tr-md border-2 border-black bg-slate-100"
            >
              {allowLocationEdit && locationSuccess && (
                <p role="status" className="relative z-20 bg-emerald-50 p-2 text-sm text-emerald-700">
                  {locationSuccess}
                </p>
              )}
              {allowLocationEdit && locationError && (
                <p role="alert" className="relative z-20 bg-red-50 p-2 text-sm text-red-700">
                  {locationError}
                </p>
              )}

              {allowLocationEdit && !editingLocation && (
                <button
                  type="button"
                  onClick={() => {
                    setLocationLatitude(provider.latitude ?? null);
                    setLocationLongitude(provider.longitude ?? null);
                    setLocationError("");
                    setLocationSuccess("");
                    setEditingLocation(true);
                  }}
                  className="absolute bottom-4 right-4 z-[500] rounded-lg border bg-white px-4 py-2 text-sm font-semibold shadow-md"
                >
                  Konumu Düzenle
                </button>
              )}

              {!editingLocation && (
                <div className="absolute right-3 top-3 z-[500] flex max-w-[calc(100%-1.5rem)] flex-wrap justify-end gap-2">
                  {hasMap ? (
                    <>
                      <a
                        target="_blank"
                        rel="noreferrer"
                        href={`https://www.google.com/maps/dir/?api=1&destination=${provider.latitude},${provider.longitude}`}
                        className="inline-flex items-center gap-1.5 rounded-lg bg-orange-500 px-3 py-2 text-xs font-bold text-white shadow-md sm:text-sm"
                      >
                        <Navigation size={16} />
                        Yol Tarifi Al
                      </a>
                      <a
                        target="_blank"
                        rel="noreferrer"
                        href={`https://www.google.com/maps/search/?api=1&query=${provider.latitude},${provider.longitude}`}
                        className="inline-flex items-center gap-1.5 rounded-lg border bg-white px-3 py-2 text-xs font-semibold text-slate-800 shadow-md sm:text-sm"
                      >
                        <ExternalLink size={15} />
                        Google Haritalar
                      </a>
                      <a
                        target="_blank"
                        rel="noreferrer"
                        href={`https://maps.apple.com/?ll=${provider.latitude},${provider.longitude}`}
                        className="inline-flex items-center gap-1.5 rounded-lg border bg-white px-3 py-2 text-xs font-semibold text-slate-800 shadow-md sm:text-sm"
                      >
                        <ExternalLink size={15} />
                        Apple Haritalar
                      </a>
                    </>
                  ) : null}
                </div>
              )}

              <div className="h-[460px] w-full sm:h-[520px]">
                {allowLocationEdit && editingLocation ? (
                  <div className="flex h-full flex-col gap-3 p-3">
                    <p className="text-sm text-slate-600">
                      Haritaya tıklayarak yeni işletme konumunu seçin.
                    </p>
                    <div className="min-h-0 flex-1 overflow-hidden rounded-xl">
                      <EditableMap
                        latitude={locationLatitude}
                        longitude={locationLongitude}
                        onChange={(point) => {
                          setLocationLatitude(point.latitude);
                          setLocationLongitude(point.longitude);
                          setLocationError("");
                        }}
                      />
                    </div>
                    <div className="flex gap-2">
                      <button
                        type="button"
                        disabled={savingLocation}
                        onClick={() => void saveOwnLocation()}
                        className="rounded-lg bg-orange-500 px-4 py-2 font-semibold text-white disabled:opacity-50"
                      >
                        {savingLocation ? "Kaydediliyor..." : "Konumu Kaydet"}
                      </button>
                      <button
                        type="button"
                        disabled={savingLocation}
                        onClick={() => setEditingLocation(false)}
                        className="rounded-lg border bg-white px-4 py-2 font-semibold"
                      >
                        İptal
                      </button>
                    </div>
                  </div>
                ) : hasMap ? (
                  <DetailMap
                    latitude={provider.latitude!}
                    longitude={provider.longitude!}
                    businessName={provider.businessName}
                  />
                ) : (
                  <div className="flex h-full items-center justify-center text-slate-500">
                    İşletme konumu henüz eklenmemiş.
                  </div>
                )}
              </div>
            </section>
          ) : null}

          {activeTab === "about" ? (
            <section
              id="hakkimizda"
              className="scroll-mt-20 min-h-[410px] rounded-b-md rounded-tr-md border-2 border-black bg-[#F8FAFC] p-6"
            >
              <div>
                <h2 className="flex items-center gap-2 text-xl font-black">
                  <Building2 className="text-emerald-600" />
                  Hakkımızda
                </h2>
                <p className="mt-1 text-sm text-slate-500">
                  İşletmemiz hakkında detaylı bilgi
                </p>
              </div>

              <div>
                <p
                  key={provider.id}
                  ref={aboutRef}
                  className="mt-4 whitespace-pre-line leading-7 text-slate-700"
                  style={
                    !aboutExpanded && aboutOverflow
                      ? {
                          display: "-webkit-box",
                          WebkitBoxOrient: "vertical",
                          WebkitLineClamp: 4,
                          overflow: "hidden",
                        }
                      : undefined
                  }
                >
                  {provider.description}
                </p>
                {aboutOverflow && (
                  <button
                    type="button"
                    onClick={() =>
                      setAboutExpandedId(aboutExpanded ? null : provider.id)
                    }
                    aria-expanded={aboutExpanded}
                    className="mt-3 text-sm font-bold text-orange-600 hover:text-orange-700"
                  >
                    {aboutExpanded ? "Daha Az Göster" : "Devamını Oku"}
                  </button>
                )}
              </div>
            </section>
          ) : null}

          {activeTab === "photos" && (
          <section
            id="fotograflar"
            className="scroll-mt-20 min-h-[410px] rounded-b-md rounded-tr-md border-2 border-black bg-[#F8FAFC] p-5"
          >
            <div className="mb-4 flex items-center justify-between">
              <div>
                <h2 className="flex items-center gap-2 text-xl font-black">
                  <ImageIcon className="text-emerald-600" />
                  Fotoğraflar
                </h2>
                <p className="text-sm text-slate-500">
                  İşletmemizden kareler
                </p>
              </div>

            </div>

            <div className="grid grid-cols-2 gap-3 md:grid-cols-5">
              {photos.length ? (
                photos.map((image, index) => (
                  <button
                    type="button"
                    key={image}
                    onClick={() => {
                      setPhoto(index);
                      setLightbox(true);
                    }}
                    className="h-36 overflow-hidden rounded-xl"
                  >
                    <img
                      src={image}
                      alt={`${provider.businessName} fotoğraf ${index + 1}`}
                      className="h-full w-full object-cover transition hover:scale-105"
                    />
                  </button>
                ))
              ) : (
                <div className="col-span-full rounded-xl bg-slate-50 p-10 text-center text-slate-500">
                  İşletme henüz fotoğraf eklememiş.
                </div>
              )}
            </div>
          </section>
          )}

          {activeTab === "reviews" && (
          <section
            id="degerlendirmeler"
            className="scroll-mt-20 min-h-[410px] rounded-b-md rounded-tr-md border-2 border-black bg-[#F8FAFC] p-6"
          >
            <div className="flex flex-wrap items-center justify-between gap-4">
              <div>
                <h2 className="flex items-center gap-2 text-xl font-black">
                  <Star className="fill-amber-400 text-amber-400" />
                  Değerlendirmeler
                </h2>
                <p className="mt-1 text-sm text-slate-500">
                  Müşterilerin işletme hakkındaki görüşleri
                </p>
              </div>
              <div className="rounded-xl bg-slate-50 px-5 py-3 text-center">
                <div className="text-2xl font-black">
                  {(reviewSummary?.reviewCount ?? 0) > 0
                    ? reviewSummary!.averageRating.toLocaleString("tr-TR", {
                        minimumFractionDigits: 1,
                        maximumFractionDigits: 1,
                      })
                    : "Yeni"}
                </div>
                <div className="text-xs text-slate-500">
                  {reviewSummary?.reviewCount ?? 0} değerlendirme
                </div>
              </div>
            </div>

            {(reviewSummary?.reviewCount ?? 0) > 0 ? (
              <div className="mt-5 space-y-3">
                {reviewSummary!.reviews.map((review) => (
                  <div key={review.id} className="rounded-xl border p-4">
                    <div className="flex flex-wrap items-center justify-between gap-2">
                      <div className="font-bold text-slate-900">
                        {review.reviewerName || "Kullanıcı"}
                      </div>
                      <div className="flex items-center gap-1 font-bold text-amber-600">
                        <Star
                          size={17}
                          className="fill-amber-400 text-amber-400"
                        />
                        {review.rating}/5
                      </div>
                    </div>

                    {review.comment ? (
                      <p className="mt-2 leading-6 text-slate-600">
                        {review.comment}
                      </p>
                    ) : null}

                    <div className="mt-2 text-xs text-slate-400">
                      {new Date(review.createdAtUtc).toLocaleDateString("tr-TR")}
                    </div>
                  </div>
                ))}
              </div>
            ) : (
              <div className="mt-5 rounded-xl border border-dashed p-8 text-center text-slate-500">
                Bu işletme için henüz değerlendirme yapılmamış.
              </div>
            )}
          </section>
          )}

          </div>

          <section className="rounded-2xl border bg-white p-5 shadow-sm">
            <div className="mb-4 flex items-center justify-between">
              <div>
                <h2 className="text-xl font-black text-emerald-800">
                  Yakındaki İşletmeler
                </h2>
                <p className="text-sm text-slate-500">
                  Bu işletmeye yakın diğer işletmeleri keşfedin.
                </p>
              </div>
              <Link
                href="/kesfet"
                className="rounded-xl border px-4 py-2 text-sm font-semibold"
              >
                Tümünü Gör →
              </Link>
            </div>
            {nearbyLoading ? (
              <div className="grid gap-3 md:grid-cols-3">
                {[0, 1, 2].map((item) => (
                  <div
                    key={item}
                    className="h-[82px] animate-pulse rounded-xl bg-slate-100"
                  />
                ))}
              </div>
            ) : nearbyProviders.length > 0 ? (
              <div className="grid gap-3 md:grid-cols-3">
                {nearbyProviders.map((item) => (
                  <Nearby key={item.id} provider={item} />
                ))}
              </div>
            ) : (
              <div className="rounded-xl border border-dashed p-5 text-center text-sm text-slate-500">
                Bu işletmenin yakınında konumu kayıtlı başka bir işletme bulunamadı.
              </div>
            )}
          </section>
        </div>

        {lightbox && photos.length > 0 && (
          <div
            className="fixed inset-0 z-[99999] isolate flex items-center justify-center bg-black/90 p-5"
            onClick={() => setLightbox(false)}
          >
            <button
              type="button"
              aria-label="Fotoğraf görünümünü kapat"
              className="absolute right-5 top-5 text-white"
              onClick={() => setLightbox(false)}
            >
              <X size={34} />
            </button>
            <button
              type="button"
              aria-label="Önceki fotoğraf"
              onClick={(event) => {
                event.stopPropagation();
                prev();
              }}
              className="absolute left-5 rounded-full bg-white/15 p-3 text-white"
            >
              <ChevronLeft size={32} />
            </button>
            <img
              onClick={(event) => event.stopPropagation()}
              src={photos[currentPhoto]}
              alt=""
              className="max-h-[90vh] max-w-[90vw] object-contain"
            />
            <button
              type="button"
              aria-label="Sonraki fotoğraf"
              onClick={(event) => {
                event.stopPropagation();
                next();
              }}
              className="absolute right-5 rounded-full bg-white/15 p-3 text-white"
            >
              <ChevronRight size={32} />
            </button>
          </div>
        )}
    </main>
  );

  if (embedded) {
    return content;
  }

  return <SiteLayout>{content}</SiteLayout>;
}

function Info({
  icon: Icon,
  title,
  value,
}: {
  icon: typeof MapPin;
  title: string;
  value: string;
}) {
  return (
    <div className="flex gap-3">
      <Icon className="mt-1 text-slate-500" size={20} />
      <div>
        <b className="text-sm">{title}</b>
        <div className="mt-1 text-sm leading-5 text-slate-700">{value}</div>
      </div>
    </div>
  );
}

function Nearby({ provider }: { provider: NearbyProvider }) {
  return (
    <a
      href={`/isletme/${provider.slug}`}
      className="flex items-center gap-3 rounded-xl border p-3 transition-colors hover:bg-slate-50"
    >
      <img
        src={`${apiBaseUrl}/api/providers/${provider.id}/image`}
        alt={provider.businessName}
        className="h-14 w-20 shrink-0 rounded-lg bg-slate-100 object-cover"
      />

      <div className="min-w-0 flex-1">
        <b className="block truncate">{provider.businessName}</b>
        <span className="block truncate text-sm text-slate-500">
          {provider.categoryName ?? ""}
        </span>

        {provider.distanceKm != null && (
          <span className="mt-0.5 block text-xs font-medium text-emerald-700">
            {provider.distanceKm < 1
              ? `${Math.max(1, Math.round(provider.distanceKm * 1000))} m`
              : `${provider.distanceKm.toFixed(1)} km`}
          </span>
        )}
      </div>

      <MapPin size={16} className="shrink-0 text-slate-500" />
    </a>
  );
}

