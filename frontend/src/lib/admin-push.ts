import { apiBaseUrl } from "@/lib/api";
import { getAccessToken } from "@/lib/auth";

export type AdminPushDeviceState =
  | "unsupported"
  | "denied"
  | "inactive"
  | "active";

function decodeBase64Url(value: string): Uint8Array<ArrayBuffer> {
  const normalized = value.replace(/-/g, "+").replace(/_/g, "/");
  const binary = atob(normalized.padEnd(Math.ceil(normalized.length / 4) * 4, "="));
  const bytes = new Uint8Array(new ArrayBuffer(binary.length));
  for (let index = 0; index < binary.length; index++) {
    bytes[index] = binary.charCodeAt(index);
  }
  return bytes;
}

function getToken(): string {
  const token = getAccessToken();
  if (!token) throw new Error("Oturum süresi doldu. Yeniden giriş yapın.");
  return token;
}

async function requestApi(path: string, init: RequestInit = {}) {
  const response = await fetch(`${apiBaseUrl}${path}`, {
    ...init,
    headers: {
      Authorization: `Bearer ${getToken()}`,
      ...(init.headers || {}),
    },
    cache: "no-store",
  });

  if (!response.ok) {
    throw new Error(`Bildirim işlemi başarısız (HTTP ${response.status}).`);
  }
  return response;
}

export function pushSupported() {
  return typeof window !== "undefined" &&
    window.isSecureContext &&
    "serviceWorker" in navigator &&
    "PushManager" in window &&
    "Notification" in window;
}

export async function getAdminPushDeviceState(): Promise<AdminPushDeviceState> {
  if (!pushSupported()) return "unsupported";
  if (Notification.permission === "denied") return "denied";

  const registration = await navigator.serviceWorker.getRegistration("/admin/");
  if (!registration) return "inactive";

  const subscription = await registration.pushManager.getSubscription();
  if (!subscription) return "inactive";

  const response = await requestApi("/api/admin/push-subscriptions/");
  const saved = await response.json() as Array<{ id: string; endpoint: string }>;
  return saved.some(item => item.endpoint === subscription.endpoint)
    ? "active" : "inactive";
}

export async function enableAdminPush() {
  if (!pushSupported()) throw new Error("Bu tarayıcı Web Push desteklemiyor.");

  const permission = await Notification.requestPermission();
  if (permission !== "granted") {
    throw new Error("Tarayıcı bildirim izni verilmedi.");
  }

  const keyResponse = await requestApi("/api/admin/push-public-key");
  const { publicKey } = await keyResponse.json() as { publicKey: string };
  if (!publicKey) throw new Error("Sunucuda VAPID açık anahtarı yapılandırılmamış.");

  const registration = await navigator.serviceWorker.register(
    "/admin-push-sw.js",
    { scope: "/admin/" }
  );

  let subscription = await registration.pushManager.getSubscription();
  if (!subscription) {
    subscription = await registration.pushManager.subscribe({
      userVisibleOnly: true,
      applicationServerKey: decodeBase64Url(publicKey),
    });
  }

  const json = subscription.toJSON();
  if (!json.endpoint || !json.keys?.p256dh || !json.keys?.auth) {
    throw new Error("Cihaz abonelik bilgileri alınamadı.");
  }

  await requestApi("/api/admin/push-subscriptions/", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({
      endpoint: json.endpoint,
      p256dh: json.keys.p256dh,
      auth: json.keys.auth,
    }),
  });
}

export async function disableAdminPush() {
  if (!pushSupported()) return;

  const registration = await navigator.serviceWorker.getRegistration("/admin/");
  const subscription = await registration?.pushManager.getSubscription();

  const response = await requestApi("/api/admin/push-subscriptions/");
  const saved = await response.json() as Array<{ id: string; endpoint: string }>;

  if (subscription) {
    const current = saved.find(item => item.endpoint === subscription.endpoint);
    if (current) {
      await requestApi(`/api/admin/push-subscriptions/${current.id}`, {
        method: "DELETE",
      });
    }
    await subscription.unsubscribe();
  }

}
