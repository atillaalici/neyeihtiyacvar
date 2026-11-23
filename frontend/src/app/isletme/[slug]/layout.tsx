import type { Metadata } from "next";
import { notFound } from "next/navigation";
import { getSeoProvider, getSeoService, getSeoCities } from "@/lib/catalog-seo";

import {
  safeJsonLd,
  siteUrl,
  slugToTitle,
} from "@/lib/seo";

type Props = {
  children: React.ReactNode;
  params: Promise<{ slug: string }>;
};

export async function generateMetadata({
  params,
}: Props): Promise<Metadata> {
  const { slug } = await params;
  const provider = await getSeoProvider(slug);

  if (!provider) {
    notFound();
  }

  const businessName = provider.businessName;
  const service = provider.serviceSlug ? await getSeoService(provider.serviceSlug) : null;
  const serviceName = service?.name ?? (provider.serviceSlug ? slugToTitle(provider.serviceSlug) : "Hizmet");
  const city = (await getSeoCities()).find(item => item.slug === provider.citySlug);
  const district = city?.districts?.find(item => item.slug === provider.districtSlug);
  const location = [district?.name ?? (provider.districtSlug ? slugToTitle(provider.districtSlug) : null), city?.name]
    .filter(Boolean).join(", ");

  const description = `${businessName}${location ? `, ${location} konumunda` : ""} ${serviceName} hizmeti sunan işletmedir. Hizmet bilgilerini ve işletme profilini Neye İhtiyaç Var'da incele.`;

  const canonical = `/isletme/${slug}`;

  return {
    title: `${businessName} | ${serviceName}`,
    description,
    alternates: {
      canonical,
    },
    openGraph: {
      title: `${businessName} | Neye İhtiyaç Var`,
      description,
      url: `${siteUrl}${canonical}`,
      type: "website",
      images: [
        {
          url: "/brand/neyeihtiyacvar-og.png",
          width: 1200,
          height: 630,
          alt: "Neye İhtiyaç Var - İhtiyacını Yaz, Doğru Hizmeti Bul",
        },
      ],
    },
  };
}

export default async function ProviderSlugLayout({
  children,
  params,
}: Props) {
  const { slug } = await params;
  const provider = await getSeoProvider(slug);

  if (!provider) {
    notFound();
  }

  const service = provider.serviceSlug ? await getSeoService(provider.serviceSlug) : null;
  const serviceName = service?.name ?? (provider.serviceSlug ? slugToTitle(provider.serviceSlug) : "Hizmet");

  const city = (await getSeoCities()).find(item => item.slug === provider.citySlug);
  const district = city?.districts?.find(item => item.slug === provider.districtSlug);
  const location = [district?.name ?? (provider.districtSlug ? slugToTitle(provider.districtSlug) : null), city?.name]
    .filter(Boolean).join(", ");

  const seoDescription = `${provider.businessName}${location ? `, ${location} konumunda` : ""} ${serviceName} hizmeti sunan işletmedir. Hizmet bilgilerini ve işletme profilini Neye İhtiyaç Var'da incele.`;

  const jsonLd = {
    "@context": "https://schema.org",
    "@type": "LocalBusiness",
    name: provider.businessName,
    url: `${siteUrl}/isletme/${slug}`,
    description: seoDescription,
    telephone: provider.publicPhone || undefined,
    address: provider.publicAddress
      ? {
          "@type": "PostalAddress",
          streetAddress: provider.publicAddress,
          addressLocality: district?.name ?? (provider.districtSlug ? slugToTitle(provider.districtSlug) : undefined),
          addressRegion: city?.name,
          addressCountry: "TR",
        }
      : undefined,
    geo:
      provider.latitude != null && provider.longitude != null
        ? {
            "@type": "GeoCoordinates",
            latitude: provider.latitude,
            longitude: provider.longitude,
          }
        : undefined,
    knowsAbout: [
      provider.serviceSlug,
      ...(provider.additionalServices ?? []),
    ]
      .filter(Boolean)
      .map((service) => slugToTitle(service!)),
  };

  const breadcrumbJsonLd = {
    "@context": "https://schema.org",
    "@type": "BreadcrumbList",
    itemListElement: [
      {
        "@type": "ListItem",
        position: 1,
        name: "Ana Sayfa",
        item: siteUrl,
      },
      {
        "@type": "ListItem",
        position: 2,
        name: serviceName,
        item:
          provider.citySlug && provider.serviceSlug
            ? `${siteUrl}/${provider.citySlug}/${provider.serviceSlug}`
            : provider.serviceSlug
              ? `${siteUrl}/hizmet/${provider.serviceSlug}`
              : `${siteUrl}/hizmetler`,
      },
      {
        "@type": "ListItem",
        position: 3,
        name: provider.businessName,
        item: `${siteUrl}/isletme/${slug}`,
      },
    ],
  };

  return (
    <>
      <script
        type="application/ld+json"
        dangerouslySetInnerHTML={{
          __html: safeJsonLd(jsonLd),
        }}
      />
      <script
        type="application/ld+json"
        dangerouslySetInnerHTML={{
          __html: safeJsonLd(breadcrumbJsonLd),
        }}
      />
      {children}
    </>
  );
}