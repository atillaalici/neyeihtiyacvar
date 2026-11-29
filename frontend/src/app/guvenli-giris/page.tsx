"use client";

import { FormEvent, useEffect, useRef, useState } from "react";
import Link from "next/link";

import { SiteLayout } from "@/components/site/SiteLayout";
import { Button } from "@/components/ui/button";
import { apiBaseUrl } from "@/lib/api";
import {
  getAccessToken,
  saveAuth,
  clearAuth,
  type AuthResponse,
} from "@/lib/auth";

const allowedDestinations = new Set([
  "/panel",
  "/admin/basvurular",
  "/admin/muhasebe",
]);

export default function MagicLoginPage() {
  const initialized = useRef(false);
  const busy = useRef(false);
  const tokenRef = useRef("");

  const [ready, setReady] = useState(false);
  const [hasToken, setHasToken] = useState(false);
  const [passwordRequired, setPasswordRequired] = useState(false);
  const [password, setPassword] = useState("");
  const [loading, setLoading] = useState(false);
  const [accountMismatch, setAccountMismatch] = useState(false);
  const [invalidSession, setInvalidSession] = useState(false);
  const [error, setError] = useState("");

  useEffect(() => {
    function readToken() {
      if (busy.current) return;

      const hash = window.location.hash;

      if (!hash && initialized.current) return;
      initialized.current = true;

      const params = new URLSearchParams(hash.slice(1));
      const token = params.get("token") ?? "";

      window.history.replaceState(
        window.history.state,
        "",
        window.location.pathname
      );

      tokenRef.current = "";
      setHasToken(false);
      setPasswordRequired(false);
      setPassword("");
      setAccountMismatch(false);
      setInvalidSession(false);
      setError("");

      if (/^[a-fA-F0-9]{64}$/.test(token)) {
        tokenRef.current = token;
        setHasToken(true);
      } else {
        setError("Geçerli bir güvenli giriş bağlantısı bulunamadı.");
      }

      setReady(true);
    }

    readToken();
    window.addEventListener("hashchange", readToken);

    return () => {
      window.removeEventListener("hashchange", readToken);
    };
  }, []);

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    if (!tokenRef.current || busy.current) return;

    busy.current = true;
    setLoading(true);
    setError("");
    setAccountMismatch(false);
    setInvalidSession(false);

    try {
      const accessToken = getAccessToken();

      const headers: Record<string, string> = {
        "Content-Type": "application/json",
      };

      if (accessToken) {
        headers.Authorization = `Bearer ${accessToken}`;
      }

      const response = await fetch(
        `${apiBaseUrl}/api/auth/magic-link/consume`,
        {
          method: "POST",
          headers,
          cache: "no-store",
          referrerPolicy: "no-referrer",
          body: JSON.stringify({
            token: tokenRef.current,
            password: passwordRequired ? password : null,
          }),
        }
      );

      if (response.status === 429) {
        setError("Çok fazla deneme yapıldı. Bir süre sonra tekrar deneyin.");
        return;
      }

      if (response.status === 401) {
        setInvalidSession(true);
        setError("Mevcut oturum doğrulanamadı.");
        return;
      }

      const data = await response.json();

      if (data.status === "account_mismatch") {
        setAccountMismatch(true);
        setError("Bu bağlantı farklı bir hesaba ait. Mevcut oturumunuz korunuyor.");
        return;
      }

      if (data.status === "password_required") {
        setPasswordRequired(true);
        return;
      }

      if (data.status === "invalid_password") {
        setPasswordRequired(true);
        setError("Şifre hatalı. Lütfen tekrar deneyin.");
        return;
      }

      if (
        !response.ok ||
        data.status !== "success" ||
        !allowedDestinations.has(data.destinationPath)
      ) {
        tokenRef.current = "";
        setHasToken(false);
        setError("Bağlantı geçersiz, kullanılmış veya süresi dolmuş. Normal giriş yapabilirsiniz.");
        return;
      }

      if (data.reuseSession !== true) {
        const auth = data.auth as AuthResponse | undefined;

        if (!auth?.accessToken || !auth.user || !auth.expiresAtUtc) {
          tokenRef.current = "";
          setHasToken(false);
          setError("Oturum oluşturulamadı. Normal giriş yapabilirsiniz.");
          return;
        }

        saveAuth(auth, false);
      }

      tokenRef.current = "";
      setPassword("");
      window.location.replace(data.destinationPath);
    } catch {
      setError("Sunucuya bağlanılamadı. Tekrar deneyebilirsiniz.");
    } finally {
      setPassword("");
      busy.current = false;
      setLoading(false);
    }
  }

  function switchAccount() {
    if (busy.current) return;

    clearAuth();
    setAccountMismatch(false);
    setInvalidSession(false);
    setPasswordRequired(false);
    setPassword("");
    setError("");
  }

  return (
    <SiteLayout>
      <section className="section-shell py-12 sm:py-16">
        <div className="mx-auto max-w-md">
          <div className="mb-8 text-center">
            <p className="text-sm font-semibold text-primary">
              Neye İhtiyaç Var?
            </p>
            <h1 className="mt-2 font-display text-3xl font-bold">
              Güvenli Giriş
            </h1>
            <p className="mt-3 text-muted-foreground">
              E-posta bağlantınızla hesabınıza güvenli şekilde devam edin.
            </p>
          </div>

          <form
            onSubmit={handleSubmit}
            className="space-y-5 rounded-2xl border border-border bg-card p-6 shadow-soft sm:p-8"
          >
            {!ready && (
              <p className="text-center text-sm text-muted-foreground">
                Bağlantı hazırlanıyor...
              </p>
            )}

            {error && (
              <div role="alert" className="rounded-xl border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">
                {error}
              </div>
            )}

            {passwordRequired && hasToken && (
              <div>
                <label htmlFor="password" className="mb-2 block text-sm font-medium">
                  Yönetici şifresi
                </label>
                <input
                  id="password"
                  type="password"
                  autoComplete="current-password"
                  value={password}
                  onChange={(event) => setPassword(event.target.value)}
                  maxLength={1024}
                  required
                  disabled={loading}
                  className="h-11 w-full rounded-xl border border-input bg-background px-3 text-sm outline-none focus:ring-2 focus:ring-primary/15"
                />
              </div>
            )}

            {ready && hasToken && !accountMismatch && !invalidSession && (
              <Button
                type="submit"
                size="lg"
                className="w-full"
                disabled={loading}
              >
                {loading
                  ? "Doğrulanıyor..."
                  : passwordRequired
                    ? "Şifremi Doğrula"
                    : "Güvenli Giriş Yap"}
              </Button>
            )}

            {(accountMismatch || invalidSession) && (
              <Button
                type="button"
                size="lg"
                className="w-full"
                disabled={loading}
                onClick={switchAccount}
              >
                Mevcut Oturumu Kapat ve Devam Et
              </Button>
            )}

            <p className="text-center text-sm">
              <Link href="/giris" className="font-medium text-primary hover:underline">
                Normal Giriş Yap
              </Link>
            </p>
          </form>
        </div>
      </section>
    </SiteLayout>
  );
}
