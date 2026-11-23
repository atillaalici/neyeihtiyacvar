import type { Metadata } from "next";

import { HomeClient } from "./home-client";
import { First500CampaignPopup } from "@/components/site/First500CampaignPopup";

export const metadata: Metadata = {
  title: "Usta Bul, Hizmet Bul ve Teklif Al",
  description:
    "Usta veya hizmet mi arıyorsunuz? Elektrikçi, tesisatçı, teknik servis, temizlik, nakliyat ve daha birçok hizmet için işletmeleri keşfedin, ihtiyacınıza uygun teklif alın.",
  keywords: [
    "neye ihtiyaç var",
    "usta bul",
    "usta bulma sitesi",
    "hizmet bul",
    "hizmet verenler",
    "işletme bul",
    "teklif al",
    "güvenilir usta bul",
    "elektrikçi bul",
    "su tesisatçısı bul",
    "klima servisi",
    "teknik servis",
    "boyacı ustası",
    "ev tadilatı",
    "ev temizliği",
    "nakliyat teklifi",
    "mobilya montajı",
    "bilgisayar tamiri",
    "bahçe bakım hizmeti",
    "özel ders",
    "Osmaniye usta bul",
  ],
  alternates: {
    canonical: "/",
  },
  openGraph: {
    type: "website",
    url: "https://neyeihtiyacvar.com",
    title: "Usta Bul, Hizmet Bul ve Teklif Al | Neye İhtiyaç Var",
    description:
      "İhtiyacınıza uygun usta, işletme ve hizmet verenleri keşfedin. Elektrik, tesisat, temizlik, nakliyat ve daha birçok hizmet için teklif alın.",
    images: [
      {
        url: "/brand/neyeihtiyacvar-og.png",
        width: 1200,
        height: 630,
        alt: "Neye İhtiyaç Var - Usta Bul, Hizmet Bul ve Teklif Al",
      },
    ],
  },
  twitter: {
    card: "summary_large_image",
    title: "Usta Bul, Hizmet Bul ve Teklif Al | Neye İhtiyaç Var",
    description:
      "İhtiyacınıza uygun hizmet verenleri keşfedin, işletmeleri inceleyin ve teklif alın.",
    images: ["/brand/neyeihtiyacvar-og.png"],
  },
};

export default function HomePage() {
  return (
    <>
      <HomeClient />
      <First500CampaignPopup />
    </>
  );
}
