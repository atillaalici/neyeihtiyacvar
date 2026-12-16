import { connection } from "next/server";
import type { MetadataRoute } from "next";
import { getSeoCatalog, getSeoProviders } from "@/lib/catalog-seo";
import { resolveServiceSlug, servicePath, toServiceSlug } from "@/lib/service-urls";
import { siteUrl } from "@/lib/seo";

export const revalidate = 900;

export default async function sitemap(): Promise<MetadataRoute.Sitemap> {
  await connection();
  const [categories, providers] = await Promise.all([getSeoCatalog(), getSeoProviders()]);
  const staticPaths = ["", "/hizmetler", "/kategoriler", "/nasil-calisir",
    "/hakkimizda", "/iletisim", "/uyelik", "/sozlesmeler"];
  const result: MetadataRoute.Sitemap = staticPaths.map(path => ({
    url: `${siteUrl}${path}`, changeFrequency: path ? "weekly" : "daily",
    priority: path ? 0.7 : 1,
  }));
  const services = new Set<string>();
  for (const category of categories) {
    result.push({ url: `${siteUrl}/kategoriler/${encodeURIComponent(category.slug)}`,
      changeFrequency: "weekly", priority: 0.75 });
    for (const service of category.services) {
      const slug = toServiceSlug(service.name);
      if (services.has(slug)) continue;
      services.add(slug);
      result.push({ url: `${siteUrl}${servicePath(service.name)}`,
        changeFrequency: "weekly", priority: 0.8 });
    }
  }
  const localPaths = new Set<string>();
  for (const provider of providers) {
    if (provider.slug) result.push({ url: `${siteUrl}/isletme/${encodeURIComponent(provider.slug)}`,
      changeFrequency: "weekly", priority: 0.8 });
    if (!provider.citySlug) continue;
    for (const raw of [provider.serviceSlug, ...(provider.additionalServices ?? [])]) {
      if (!raw) continue;
      const slug = resolveServiceSlug(raw);
      if (services.has(slug)) localPaths.add(`/${encodeURIComponent(provider.citySlug)}/${encodeURIComponent(slug)}`);
    }
  }
  for (const path of localPaths) result.push({ url: `${siteUrl}${path}`,
    changeFrequency: "weekly", priority: 0.85 });
  // Works have no standalone SEO route. UUID aliases and account screens stay out.
  return [...new Map(result.map(item => [item.url, item])).values()];
}
