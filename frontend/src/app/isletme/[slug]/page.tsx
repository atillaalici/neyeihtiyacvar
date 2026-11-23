import { notFound } from "next/navigation";

import ProviderProfileView from "@/components/provider/ProviderProfileView";
import { getSeoProvider } from "@/lib/catalog-seo";

export default async function ProviderDetailPage({
  params,
}: {
  params: Promise<{ slug: string }>;
}) {
  const { slug } = await params;
  const provider = await getSeoProvider(slug);

  if (!provider) {
    notFound();
  }

  return <ProviderProfileView initialProvider={provider} />;
}
