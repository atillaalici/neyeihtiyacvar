import type { Metadata } from "next";
import { permanentRedirect, notFound } from "next/navigation";
import { getSeoCatalog } from "@/lib/catalog-seo";
import { legacyCategoryPaths } from "@/lib/service-urls";

import {
  siteUrl,
  slugToTitle,
} from "@/lib/seo";

type Props = {
  children: React.ReactNode;
  params: Promise<{ slug: string }>;
};

async function getCategory(slug: string) {
  if (legacyCategoryPaths[slug]) permanentRedirect(legacyCategoryPaths[slug]);
  const category = (await getSeoCatalog()).find(item => item.slug === slug);
  if (!category) notFound();
  return category;
}

export async function generateMetadata({
  params,
}: Props): Promise<Metadata> {
  const { slug } = await params;
  const category = await getCategory(slug);
  const name = category?.name ?? slugToTitle(slug);
  const description = category
    ? `${name} kategorisindeki ${category.services.slice(0, 5).map(service => service.name).join(", ")} ve benzeri hizmetleri incele, ihtiyacına uygun işletmeleri bul.`
    : `${name} hizmetlerini ve uygun işletmeleri Neye İhtiyaç Var'da keşfet.`;

  const canonical = `/kategoriler/${slug}`;

  return {
    title: `${name} Hizmetleri`,
    description,
    alternates: {
      canonical,
    },
    openGraph: {
      title: `${name} Hizmetleri | Neye İhtiyaç Var`,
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

export default function CategorySlugLayout({ children }: Props) {
  return children;
}