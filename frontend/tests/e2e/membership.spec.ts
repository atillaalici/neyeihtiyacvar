import { expect, test } from "@playwright/test";

const availability = "**/api/promotions/first500/availability";
const offer = {
  planCode: "kobi",
  durationMonths: 12,
  annualPrice: 1800,
  available: true,
  remaining: 1,
};

test("Kayıt için yalnızca KOBİ sunulur, haklar ve fiyat API'den gelir", async ({ page }) => {
  await page.route("**/api/membership-plans", route => route.fulfill({
    json: [{
      id: "test", code: "kobi", name: "KOBİ", description: "Yıllık",
      annualPrice: 1800, effectiveAnnualPrice: 1440, monthlyEquivalent: 120,
      serviceLimit: 2, workLimit: 5, features: { videoEnabled: true },
    }],
  }));
  await page.goto("/uyelik");
  const card = page.locator("main article");
  await expect(card).toHaveCount(1);
  await expect(card).toContainText("1.440 TL");
  await expect(card).toContainText("2 hizmet grubu");
  await expect(card).toContainText("Her grupta 5 alt hizmet");
  await expect(card.getByRole("link", { name: "İşletme Kaydına Başla" }))
    .toHaveAttribute("href", "/kayit?hesap=isletme&paket=kobi");
});

test("Eski paket bağlantısı İlk 500 hakkını atlamaz", async ({ page }) => {
  await page.route(availability, route => route.fulfill({ json: offer }));
  await page.goto("/uyelik/odeme?paket=avantaj");
  await expect(page.getByText("Hediyemi Kullan ve Devam Et")).toBeVisible();
  await expect(page.getByText("Fatura Bilgileri", { exact: true })).toHaveCount(0);
  await expect(page.getByText("Daha fazla hizmet alanına mı ihtiyacınız var?")).toHaveCount(0);
});

test("Kontenjan bittiğinde güncel fiyat gösterilir ve ödeme onay bekler", async ({ page }) => {
  await page.route(availability, route => route.fulfill({
    json: { ...offer, available: false, remaining: 0 },
  }));
  await page.route("**/api/membership-plans", route => route.fulfill({
    json: [{ code: "kobi", name: "KOBİ", annualPrice: 1800, effectiveAnnualPrice: 1440 }],
  }));
  await page.goto("/uyelik/odeme");
  await expect(page.getByText("Fatura Bilgileri", { exact: true })).toBeVisible();
  await expect(page.getByText("1.440 TL", { exact: true })).toBeVisible();
  await expect(page.getByRole("button", { name: "Ödemeye Geç", exact: true })).toBeDisabled();
});

for (const status of [200, 503]) {
  test("Kampanya doğrulanamazsa ödeme açılmaz, HTTP " + status, async ({ page }) => {
    await page.route(availability, route => route.fulfill({
      status, json: { available: false, remaining: 0 },
    }));
    await page.goto("/uyelik/odeme");
    await expect(page.getByText(/Kampanya bilgisi doğrulanamadı/)).toBeVisible();
    await expect(page.getByText("Fatura Bilgileri", { exact: true })).toHaveCount(0);
    await expect(page.getByText("Ödemeye Geç", { exact: true })).toHaveCount(0);
  });
}

test("Eski yükseltme bağlantısı yeni bir satın alma başlatmaz", async ({ page }) => {
  await page.goto("/uyelik/odeme?mode=upgrade&planId=eski");
  await expect(page.getByRole("heading", { name: "Geçersiz işlem" })).toBeVisible();
  await expect(page.getByText("Ödemeye Geç", { exact: true })).toHaveCount(0);
});
