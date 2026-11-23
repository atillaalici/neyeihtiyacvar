import Image from "next/image";
import Link from "next/link";
import { MapPin, Star } from "lucide-react";

type ServiceProvider = {
  id: string;
  slug: string;
  businessName: string;
  shortDescription?: string | null;
  serviceSlug?: string | null;
  citySlug?: string | null;
  districtSlug?: string | null;
  rating?: number | null;
  reviewCount?: number | null;
};

function humanizeSlug(value?: string | null) {
  if (!value) return "";

  return value
    .split("-")
    .filter(Boolean)
    .map(
      (part) =>
        part.charAt(0).toLocaleUpperCase("tr-TR") + part.slice(1),
    )
    .join(" ");
}

export function ServiceProviderCard({
  provider,
}: {
  provider: ServiceProvider;
}) {
  const rating =
    typeof provider.rating === "number" &&
    Number.isFinite(provider.rating) &&
    provider.rating >= 0 &&
    provider.rating <= 5
      ? provider.rating
      : null;

  const reviewCount = provider.reviewCount ?? 0;
  const hasReviews = reviewCount > 0 && rating !== null;

  const location = [
    humanizeSlug(provider.citySlug),
    humanizeSlug(provider.districtSlug),
  ]
    .filter(Boolean)
    .join(" / ");

  return (
    <article className="flex h-full flex-col overflow-hidden rounded-2xl border border-orange-100 bg-white shadow-sm transition duration-200 hover:-translate-y-0.5 hover:shadow-md">
      <div className="relative h-28 w-full overflow-hidden border-b border-border bg-gradient-to-br from-primary/10 via-cream to-background">
        <Image
          src={`/api/provider-image/${provider.id}`}
          alt={`${provider.businessName} işletme görseli`}
          fill
          sizes="(max-width: 767px) 50vw, 25vw"
          className="object-cover"
        />
      </div>

      <div className="flex flex-1 flex-col p-3 sm:p-4">
        <h3 className="truncate text-sm font-extrabold text-slate-900 sm:text-base">
          {provider.businessName}
        </h3>

        {provider.serviceSlug ? (
          <p className="mt-0.5 truncate text-xs font-medium text-orange-700 sm:text-sm">
            {humanizeSlug(provider.serviceSlug)}
          </p>
        ) : null}

        <div className="mt-3 border-y border-orange-100 py-2.5">
          <div
            className={`flex items-center gap-1 ${
              hasReviews ? "text-amber-500" : "text-orange-300"
            }`}
          >
            {Array.from({ length: 5 }).map((_, index) => (
              <Star
                key={index}
                className={`h-4 w-4 ${
                  hasReviews && index < Math.round(rating ?? 0)
                    ? "fill-current"
                    : ""
                }`}
              />
            ))}

            {hasReviews ? (
              <strong className="ml-2 text-sm text-slate-900">
                {rating?.toLocaleString("tr-TR", {
                  minimumFractionDigits: 1,
                  maximumFractionDigits: 1,
                })}
              </strong>
            ) : null}
          </div>

          <p className="mt-1 text-[11px] font-semibold text-orange-700 sm:text-xs">
            {hasReviews
              ? `${reviewCount} gerçek değerlendirme`
              : "Henüz değerlendirme yok"}
          </p>
        </div>

        {location ? (
          <div className="mt-3 flex items-center gap-1.5 text-xs text-muted-foreground sm:text-sm">
            <MapPin className="h-3.5 w-3.5 shrink-0" />
            <span className="truncate">{location}</span>
          </div>
        ) : null}

        {provider.shortDescription ? (
          <p className="mt-2 line-clamp-2 min-h-8 text-xs leading-4 text-muted-foreground">
            {provider.shortDescription}
          </p>
        ) : null}

        <Link
          href={`/isletme/${provider.slug}`}
          className="mt-auto inline-flex w-full items-center justify-center rounded-xl bg-orange-500 px-3 py-2 text-xs font-bold text-white transition hover:bg-orange-600 sm:text-sm"
        >
          İşletmeyi İncele
        </Link>
      </div>
    </article>
  );
}
