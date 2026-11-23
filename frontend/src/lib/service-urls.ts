// Preserve published URLs. Normalization must never silently rename live pages.
const publishedSlugs: Record<string, string> = {
  "cit-duvar-ve-dis-mekan-yapilari": "cit-duvar-ve-dis-mek-n-yapilari",
  "tadilat-boya-ve-ic-mekan": "tadilat-boya-ve-ic-mek-n",
  "ev-ve-mekan-temizligi": "ev-ve-mek-n-temizligi",
};

const serviceAliases: Record<string, string> = {
  elektrikci: "elektrik-tesisati-ve-ariza",
  "su-tesisatcisi": "su-sihhi-tesisat-ve-kanalizasyon",
  "bilgisayar-teknik-servisi": "elektronik-telefon-ve-bilgisayar-tamiri",
  "cep-telefonu-ve-tablet-tamiri": "elektronik-telefon-ve-bilgisayar-tamiri",
  "giyim-ve-tekstil-urunleri": "giyim-tekstil-ve-kisisel-urunler",
  aricilik: "hayvancilik-aricilik-ve-yem-hizmetleri",
  "kucukbas-hayvancilik": "hayvancilik-aricilik-ve-yem-hizmetleri",
  "mobilya-montaji": "mobilya-montaj-tamir-ve-doseme",
  "marangoz-ve-agac-isleme": "mobilya-imalati-ve-marangozluk",
  "web-sitesi-kurulumu-ve-yazilim-gelistirme": "web-mobil-uygulama-ve-yazilim",
  "tabela-ve-reklam": "dijital-pazarlama-ve-icerik-yonetimi",
  hafriyat: "insaat-beton-ve-hafriyat",
  "hafriyat-isleri": "insaat-beton-ve-hafriyat",
};

export function normalizeServiceSlug(value: string): string {
  // Route params may retain percent encoding; accept previously shared display-name
  // links as well as normal slugs. Malformed encodings remain unknown (404).
  try { value = decodeURIComponent(value); } catch { /* Not a valid encoded alias. */ }
  return value.trim().toLocaleLowerCase("tr-TR")
    .replaceAll("ı", "i").replaceAll("ğ", "g").replaceAll("ü", "u")
    .replaceAll("ş", "s").replaceAll("ö", "o").replaceAll("ç", "c")
    .normalize("NFD").replace(/[\u0300-\u036f]/g, "")
    .replace(/[^a-z0-9]+/g, "-").replace(/^-+|-+$/g, "");
}

export function toServiceSlug(value: string): string {
  const slug = normalizeServiceSlug(value);
  return publishedSlugs[slug] ?? slug;
}

export function resolveServiceSlug(value: string): string {
  const slug = normalizeServiceSlug(value);
  return toServiceSlug(serviceAliases[slug] ?? slug);
}

export function servicePath(value: string): string {
  return `/hizmet/${encodeURIComponent(toServiceSlug(value))}`;
}

// Only clear category equivalents are redirected. Mixed retired categories
// (usta-tamir, ev-yasam, digerleri) deliberately return 404 rather than a false match.
export const legacyCategoryPaths: Record<string, string> = {
  "teknoloji-yazilim": "/kategoriler/teknoloji-yazilim-ve-dijital-hizmetler",
  "tarim-hayvancilik": "/kategoriler/tarim-hayvancilik-ve-evcil-hayvanlar",
  otomotiv: "/kategoriler/otomotiv-ve-arac-hizmetleri",
  emlak: "/kategoriler/emlak-gayrimenkul-ve-konaklama",
  "saglik-bakim": "/kategoriler/saglik-bakim-ve-danismanlik",
  egitim: "/kategoriler/egitim-kurs-ve-ozel-ders",
  "alisveris-magazalar": "/kategoriler/alisveris-magazalar-ve-perakende",
  "profesyonel-hizmetler": "/kategoriler/profesyonel-ve-kurumsal-hizmetler",
  "spor-fitness": "/hizmet/spor-fitness-ve-bireysel-antrenman",
  "nakliye-tasima": "/kategoriler/nakliyat-lojistik-ve-kurye",
  "turizm-konaklama": "/kategoriler/emlak-gayrimenkul-ve-konaklama",
  "yeme-icme": "/kategoriler/yeme-icme-ve-gida",
  organizasyon: "/kategoriler/organizasyon-etkinlik-ve-eglence",
  "insaat-yapi": "/kategoriler/tadilat-insaat-ve-yapi",
  "guzellik-kisisel-bakim": "/kategoriler/guzellik-kisisel-bakim-ve-spor",
};
