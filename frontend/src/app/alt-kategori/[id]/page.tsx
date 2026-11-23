import { notFound, permanentRedirect } from "next/navigation";
import { getSeoCatalog } from "@/lib/catalog-seo";
import { servicePath } from "@/lib/service-urls";

export default async function SubcategoryPage({ params }: {
  params: Promise<{ id: string }>;
}) {
  const { id } = await params;
  if (!/^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(id)) notFound();
  for (const category of await getSeoCatalog()) {
    const service = category.services.find(item => item.id === id);
    if (service) permanentRedirect(servicePath(service.name));
  }
  notFound();
}
