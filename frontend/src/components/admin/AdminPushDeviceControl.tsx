"use client";

import { useEffect, useState } from "react";
import {
  disableAdminPush,
  enableAdminPush,
  getAdminPushDeviceState,
  type AdminPushDeviceState,
} from "@/lib/admin-push";

export function AdminPushDeviceControl() {
  const [state, setState] = useState<AdminPushDeviceState | "loading">("loading");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");

  useEffect(() => {
    let active = true;
    getAdminPushDeviceState()
      .then((value) => { if (active) setState(value); })
      .catch(() => { if (active) setState("inactive"); });
    return () => { active = false; };
  }, []);

  async function toggle() {
    setBusy(true);
    setError("");
    try {
      if (state === "active") await disableAdminPush();
      else await enableAdminPush();
      setState(await getAdminPushDeviceState());
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : "Bildirim işlemi başarısız.");
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="mt-5 rounded-2xl border border-border bg-card p-5">
      <h2 className="font-semibold">Bu cihazda telefon bildirimi</h2>
      <p className="mt-1 text-sm text-muted-foreground">
        Yeni işletme başvurularını bu cihazda bildirim olarak alın.
        Yönetici hesabınızın telefon bildirimi tercihi de açık olmalıdır.
      </p>
      <div className="mt-4 flex flex-wrap items-center gap-3">
        <button
          type="button"
          onClick={() => void toggle()}
          disabled={busy || state === "loading" ||
            state === "unsupported" || state === "denied"}
          className="rounded-xl bg-primary px-4 py-2 text-sm font-semibold text-primary-foreground disabled:opacity-50"
        >
          {busy ? "İşleniyor..." :
            state === "active" ? "Bu Cihazda Bildirimi Kapat" :
            "Bu Cihazda Bildirimi Aç"}
        </button>
        <span className="text-sm text-muted-foreground">
          {state === "active" ? "Cihaz aboneliği kayıtlı" :
            state === "denied" ? "Tarayıcı bildirim izni engellenmiş" :
            state === "unsupported" ? "Bu tarayıcı desteklemiyor" :
            state === "loading" ? "Kontrol ediliyor..." : "Cihaz aboneliği kapalı"}
        </span>
      </div>
      {error && <p className="mt-3 text-sm text-red-600">{error}</p>}
    </div>
  );
}
