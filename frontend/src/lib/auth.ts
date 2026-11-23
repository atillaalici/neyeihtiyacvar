export type AuthUser = {
  id: string;
  email: string;
  phoneNumber: string | null;
  displayName: string;
  citySlug: string | null;
  districtSlug: string | null;
  whatsAppNumber: string | null;
  neighborhood: string | null;
  street: string | null;
  buildingNo: string | null;
  apartmentNo: string | null;
  openAddress: string | null;
  createdAtUtc: string;
  role: "user" | "provider" | "admin";
  emailVerified: boolean;
  phoneVerified: boolean;
};

export type AuthResponse = {
  accessToken: string;
  expiresAtUtc: string;
  user: AuthUser;
};

const tokenKey = "neyeihtiyacvar.accessToken";
const userKey = "neyeihtiyacvar.user";
const expiresKey = "neyeihtiyacvar.expiresAtUtc";

type AuthStorage = Storage;

function activeStorage(): AuthStorage {
  const sessionToken = sessionStorage.getItem(tokenKey);
  return sessionToken ? sessionStorage : localStorage;
}

export function saveAuth(response: AuthResponse, rememberMe = true) {
  if (typeof window === "undefined") return;

  const storage = rememberMe ? localStorage : sessionStorage;
  const other = rememberMe ? sessionStorage : localStorage;

  for (const key of [tokenKey, userKey, expiresKey]) {
    other.removeItem(key);
  }

  storage.setItem(tokenKey, response.accessToken);
  storage.setItem(userKey, JSON.stringify(response.user));
  storage.setItem(expiresKey, response.expiresAtUtc);

  window.dispatchEvent(new Event("auth-changed"));
}

export function updateStoredUser(user: AuthUser) {
  if (typeof window === "undefined") return;

  activeStorage().setItem(userKey, JSON.stringify(user));
  window.dispatchEvent(new Event("auth-changed"));
}

export function clearAuth() {
  if (typeof window === "undefined") return;

  for (const storage of [localStorage, sessionStorage]) {
    for (const key of [tokenKey, userKey, expiresKey]) {
      storage.removeItem(key);
    }
  }

  window.dispatchEvent(new Event("auth-changed"));
}

export function getAccessToken() {
  if (typeof window === "undefined") return null;

  const storage = activeStorage();
  const token = storage.getItem(tokenKey);
  const expiresAtUtc = storage.getItem(expiresKey);

  if (!token || !expiresAtUtc) return null;

  if (new Date(expiresAtUtc).getTime() <= Date.now()) {
    clearAuth();
    return null;
  }

  return token;
}

export function getStoredUser(): AuthUser | null {
  if (typeof window === "undefined") return null;

  const raw = activeStorage().getItem(userKey);
  if (!raw) return null;

  try {
    return JSON.parse(raw) as AuthUser;
  } catch {
    clearAuth();
    return null;
  }
}
