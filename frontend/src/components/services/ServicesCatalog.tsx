"use client";

import Link from "next/link";
import { ArrowRight, Search, Sparkles } from "lucide-react";
import { useMemo, useState } from "react";

import { SiteLayout } from "@/components/site/SiteLayout";




type CatalogService = {
  slug: string;
  name: string;
};

type CatalogCategory = {
  slug: string;
  name: string;
  services: CatalogService[];
};



export default function ServicesCatalog({ catalog }: { catalog: CatalogCategory[] }) {
  const [query, setQuery] = useState("");

  const filteredCatalog = useMemo(() => {
    const value = query
      .trim()
      .toLocaleLowerCase("tr-TR");

    if (!value) {
      return catalog;
    }

    return catalog
      .map((category) => {
        const categoryMatch = category.name
          .toLocaleLowerCase("tr-TR")
          .includes(value);

        if (categoryMatch) {
          return category;
        }

        return {
          ...category,
          services: category.services.filter((service) =>
            service.name
              .toLocaleLowerCase("tr-TR")
              .includes(value),
          ),
        };
      })
      .filter(
        (category) =>
          category.name
            .toLocaleLowerCase("tr-TR")
            .includes(value) ||
          category.services.length > 0,
      );
  }, [catalog, query]);

  const totalServices = catalog.reduce(
    (sum, category) => sum + category.services.length,
    0,
  );

  return (
    <SiteLayout>
      <main className="section-shell py-10 sm:py-14 lg:py-16">
        <section className="rounded-[30px] border border-orange-100 bg-gradient-to-b from-orange-50/70 to-white p-5 shadow-sm sm:p-8">
          <span className="inline-flex items-center gap-1.5 rounded-full bg-orange-100 px-3 py-1 text-xs font-bold uppercase tracking-[0.14em] text-orange-700">
            <Sparkles className="h-3.5 w-3.5" />
            Hizmet Kataloğu
          </span>

          <h1 className="mt-3 font-display text-3xl font-bold tracking-tight sm:text-4xl">
            Tüm hizmetleri keşfet
          </h1>

          <p className="mt-3 max-w-2xl text-muted-foreground">
            Gerçek hizmet kataloğumuzdan ihtiyacını seç. Hizmete tıkladığında o hizmeti veren işletmeleri listeleyelim.
          </p>

          <div className="relative mt-6 max-w-2xl">
            <Search className="pointer-events-none absolute left-4 top-1/2 h-5 w-5 -translate-y-1/2 text-orange-500" />
            <input
              value={query}
              onChange={(event) => setQuery(event.target.value)}
              aria-label="Hizmet kataloğunda ara"
              placeholder="Hizmet ara... Örn: elektrikçi, bilgisayar, nakliye"
              className="h-12 w-full rounded-2xl border border-orange-100 bg-white pl-12 pr-4 text-sm outline-none transition focus:border-orange-300 focus:ring-2 focus:ring-orange-100"
            />
          </div>

            <p className="mt-3 text-xs text-muted-foreground">
              {catalog.length} kategori • {totalServices} hizmet
            </p>
        </section>

        {filteredCatalog.length === 0 ? (
          <div className="mt-8 rounded-2xl border border-orange-100 bg-white p-8 text-center shadow-sm">
            <Search className="mx-auto h-8 w-8 text-orange-500" />
            <h2 className="mt-3 font-bold">Hizmet bulunamadı</h2>
            <p className="mt-1 text-sm text-muted-foreground">
              Farklı bir kelimeyle tekrar arayabilirsin.
            </p>
          </div>
        ) : (
          <div className="mt-8 grid gap-4 md:grid-cols-2 xl:grid-cols-3">
            {filteredCatalog.map((category) => (
              <section
                key={category.slug}
                className="overflow-hidden rounded-[24px] border border-orange-100 bg-white shadow-sm"
              >
                <div className="border-b border-orange-100 bg-orange-50/60 px-5 py-4">
                  <h2 className="font-display text-xl font-bold">
                    {category.name}
                  </h2>
                  <p className="mt-1 text-xs text-muted-foreground">
                    {category.services.length} hizmet
                  </p>
                </div>

                <div className="p-3">
                  {category.services.length > 0 ? (
                    <div className="space-y-1">
                      {category.services.map((service) => (
                        <Link
                          key={`${category.slug}-${service.slug}`}
                          href={`/hizmet/${encodeURIComponent(service.slug)}`}
                          className="group flex items-center justify-between rounded-xl px-3 py-3 text-sm transition hover:bg-orange-50"
                        >
                          <span className="font-medium text-slate-800">
                            {service.name}
                          </span>

                          <ArrowRight className="h-4 w-4 text-orange-400 transition group-hover:translate-x-0.5 group-hover:text-orange-600" />
                        </Link>
                      ))}
                    </div>
                  ) : (
                    <Link
                      href={`/kesfet?kategori=${encodeURIComponent(category.slug)}`}
                      className="flex items-center justify-between rounded-xl px-3 py-3 text-sm font-medium text-slate-800 transition hover:bg-orange-50"
                    >
                      Bu kategorideki işletmeleri gör
                      <ArrowRight className="h-4 w-4 text-orange-500" />
                    </Link>
                  )}
                </div>
              </section>
            ))}
          </div>
        )}
      </main>
    </SiteLayout>
  );
}