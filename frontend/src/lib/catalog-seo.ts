import "server-only";
import { cache } from "react";
import { serverApiBaseUrl } from "@/lib/seo";
import { resolveServiceSlug, toServiceSlug } from "@/lib/service-urls";
import type { Provider } from "@/components/provider/ProviderProfileView";

export type PublicListingProvider = Provider & {
  categorySlug: string;
  serviceSlug: string;
  citySlug: string;
  districtSlug: string;
  additionalServices: string[];
};

export type SeoService = {
  id: string;
  name: string;
  works: { id: string; name: string }[];
};
export type SeoCategory = {
  id: string;
  name: string;
  slug: string;
  services: SeoService[];
};
export type SeoServiceMatch = {
  id: string;
  name: string;
  slug: string;
  categorySlug: string;
  categoryName: string;
};

export async function fetchSeoJson<T>(path: string): Promise<T> {
  const response = await fetch(`${serverApiBaseUrl}${path}`, {
    next: { revalidate: 900, tags: ["public-seo"] },
  });
  // API outages must not be cached as an empty catalog or a successful sitemap.
  if (!response.ok) throw new Error(`Public SEO API unavailable (${response.status})`);
  return response.json() as Promise<T>;
}

export const getSeoCatalog = cache(async (): Promise<SeoCategory[]> => {
  const result = await fetchSeoJson<SeoCategory[]>("/api/categories/tree");
  if (!Array.isArray(result) || result.length === 0 ||
      result.some(c => !c.id || !c.slug || !Array.isArray(c.services))) {
    throw new Error("Public SEO catalog is invalid or empty");
  }
  return result;
});

export const getSeoProviders = cache(async (): Promise<PublicListingProvider[]> => {
  const result = await fetchSeoJson<PublicListingProvider[]>("/api/providers");
  if (!Array.isArray(result)) throw new Error("Public provider list is invalid");
  return result;
});

export const getSeoService = cache(async (requested: string): Promise<SeoServiceMatch | null> => {
  const slug = resolveServiceSlug(requested);
  for (const category of await getSeoCatalog()) {
    for (const group of category.services) {
      if (toServiceSlug(group.name) === slug) {
        return { id: group.id, name: group.name, slug,
          categorySlug: category.slug, categoryName: category.name };
      }
    }
  }
  return null;
});

export const getSeoGroupProviders = cache(async (id: string): Promise<PublicListingProvider[]> => {
  const providers = await fetchSeoJson<PublicListingProvider[]>(`/api/providers?categoryServiceId=${encodeURIComponent(id)}`);
  if (!Array.isArray(providers)) throw new Error("Public service provider list is invalid");
  return [...new Map(providers.map(p => [p.id, p])).values()];
});

export const getSeoCities = cache(async () => {
  const cities = await fetchSeoJson<{ slug: string; name: string; districts?: { slug: string; name: string }[] }[]>("/api/locations");
  if (!Array.isArray(cities)) throw new Error("Public location list is invalid");
  return cities;
});

export const getSeoProvider = cache(async (slug: string): Promise<Provider | null> => {
  const response = await fetch(`${serverApiBaseUrl}/api/providers/${encodeURIComponent(slug)}`, {
    next: { revalidate: 900, tags: ["public-seo"] },
  });
  if (response.status === 404) return null;
  if (!response.ok) throw new Error(`Public provider API unavailable (${response.status})`);
  return response.json() as Promise<Provider>;
});
