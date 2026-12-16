import { connection } from "next/server";
import ServicesCatalog from "@/components/services/ServicesCatalog";
import { getSeoCatalog } from "@/lib/catalog-seo";
import { toServiceSlug } from "@/lib/service-urls";

export default async function ServicesPage() {
  await connection();
  const categories = await getSeoCatalog();
  return <ServicesCatalog catalog={categories.map(category => ({
    slug: category.slug,
    name: category.name,
    services: category.services.map(service => ({
      name: service.name, slug: toServiceSlug(service.name),
    })),
  }))} />;
}
