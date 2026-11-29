"use client";

import { useEffect, useMemo, useState } from "react";
import { apiBaseUrl } from "@/lib/api";
import type { ABCSelection } from "./CategoryABCSelector";

type Work = { id: string; name: string };
type Service = { id: string; name: string; works: Work[] };
type Category = { id: string; name: string; services: Service[] };

type Props = {
  value: ABCSelection;
  onChange: (value: ABCSelection) => void;
  serviceLimit: number;
  workLimit: number | null;
};

export function RegistrationServiceSelector({
  value, onChange, serviceLimit, workLimit,
}: Props) {
  const [categories, setCategories] = useState<Category[]>([]);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState("");
  const [error, setError] = useState("");
  const [open, setOpen] = useState(false);
  const [editing, setEditing] = useState("");
  const [categoryId, setCategoryId] = useState("");
  const [serviceId, setServiceId] = useState("");
  const [works, setWorks] = useState<string[]>([]);
  const [search, setSearch] = useState("");

  useEffect(() => {
    const controller = new AbortController();
    fetch(`${apiBaseUrl}/api/categories/tree`, {
      cache: "no-store",
      signal: controller.signal,
    })
      .then(async (res) => {
        if (!res.ok) throw new Error();
        return (await res.json()) as Category[];
      })
      .then(setCategories)
      .catch(() => {
        if (!controller.signal.aborted)
          setLoadError("Hizmetler yüklenemedi. Sayfayı yenileyin.");
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false);
      });
    return () => controller.abort();
  }, []);

  const catalog = useMemo(() =>
    categories.flatMap(category =>
      category.services.map(service => ({ category, service }))
    ), [categories]);

  const category = categories.find(c => c.id === categoryId);
  const service = category?.services.find(s => s.id === serviceId);

  const results = useMemo(() => {
    const q = search.trim().toLocaleLowerCase("tr-TR");
    if (q.length < 2) return [];
    return catalog.filter(({ service }) =>
      service.name.toLocaleLowerCase("tr-TR").includes(q) ||
      service.works.some(w =>
        w.name.toLocaleLowerCase("tr-TR").includes(q)
      )
    ).slice(0, 20);
  }, [catalog, search]);

  function close() {
    setOpen(false);
    setEditing("");
    setCategoryId("");
    setServiceId("");
    setWorks([]);
    setSearch("");
    setError("");
  }

  function choose(c: Category, s: Service) {
    if (value.categoryServiceIds.includes(s.id) && s.id !== editing) {
      setError("Bu hizmet grubu zaten eklenmiş.");
      return;
    }
    setCategoryId(c.id);
    setServiceId(s.id);
    setWorks(s.id === editing
      ? s.works.filter(w =>
          value.categoryLibraryWorkIds.includes(w.id)
        ).map(w => w.id)
      : []);
    setSearch("");
    setError("");
  }

  function edit(id: string) {
    const item = catalog.find(x => x.service.id === id);
    if (!item) return;
    setEditing(id);
    setCategoryId(item.category.id);
    setServiceId(id);
    setWorks(item.service.works.filter(w =>
      value.categoryLibraryWorkIds.includes(w.id)
    ).map(w => w.id));
    setSearch("");
    setError("");
    setOpen(true);
  }

  function retainedWorks(groups: string[]) {
    const allowed = new Set(catalog
      .filter(x => groups.includes(x.service.id))
      .flatMap(x => x.service.works.map(w => w.id)));
    return value.categoryLibraryWorkIds.filter(id => allowed.has(id));
  }

  function remove(id: string) {
    const groups = value.categoryServiceIds.filter(x => x !== id);
    onChange({
      categoryServiceIds: groups,
      categoryLibraryWorkIds: retainedWorks(groups),
    });
  }

  function save() {
    if (!service || !works.length) {
      setError("En az bir iş seçmelisiniz.");
      return;
    }
    const groups = value.categoryServiceIds.filter(id => id !== editing);
    if (groups.includes(service.id) || groups.length >= serviceLimit) {
      setError("Hizmet grubu hakkınızı kontrol edin.");
      return;
    }
    if (workLimit !== null && works.length > workLimit) {
      setError("İş seçimi paket limitini aşıyor.");
      return;
    }
    onChange({
      categoryServiceIds: [...groups, service.id],
      categoryLibraryWorkIds: [...new Set([
        ...retainedWorks(groups), ...works,
      ])],
    });
    close();
  }

  const field = "mt-1 w-full min-w-0 rounded-xl border border-slate-200 bg-white p-3 text-sm";

  if (loading) return <p className="text-sm">Hizmetler yükleniyor...</p>;
  if (loadError) return <p className="text-sm text-red-600">{loadError}</p>;

  return (
    <div className="space-y-3">
      <div className="flex items-center justify-between rounded-xl bg-slate-50 p-3 text-sm font-semibold">
        <span>Hizmet grubu hakkınız</span>
        <span className="text-orange-600">
          {value.categoryServiceIds.length}/{serviceLimit}
        </span>
      </div>

      {value.categoryServiceIds.map((id, index) => {
        const item = catalog.find(x => x.service.id === id);
        const selected = item?.service.works.filter(w =>
          value.categoryLibraryWorkIds.includes(w.id)
        ) ?? [];

        return (
          <div key={id} className="rounded-xl border border-slate-200 p-3">
            <p className="text-xs font-bold text-orange-600">
              {index + 1}. Hizmet grubu
            </p>
            <p className="mt-1 text-sm font-bold">
              {item?.service.name ?? "Bilinmeyen hizmet"}
            </p>
            <p className="text-xs text-slate-500">{item?.category.name}</p>
            <div className="mt-3 space-y-1">
              {selected.map(w => (
                <p key={w.id} className="text-sm">
                  <span className="mr-2 text-emerald-600">✓</span>{w.name}
                </p>
              ))}
              {!selected.length && (
                <p className="text-xs text-amber-700">İş seçimi eksik.</p>
              )}
            </div>
            <div className="mt-3 flex gap-2 border-t pt-3">
              <button type="button" disabled={open || !item}
                onClick={() => edit(id)}
                className="flex-1 rounded-lg border border-orange-200 py-2.5 text-sm font-bold text-orange-600 disabled:opacity-40">
                Düzenle
              </button>
              <button type="button" disabled={open}
                onClick={() => remove(id)}
                className="flex-1 rounded-lg border border-red-200 py-2.5 text-sm font-bold text-red-600 disabled:opacity-40">
                Kaldır
              </button>
            </div>
          </div>
        );
      })}

      {!open && value.categoryServiceIds.length < serviceLimit && (
        <button type="button" onClick={() => { close(); setOpen(true); }}
          className="w-full rounded-xl border-2 border-dashed border-orange-200 p-4 text-sm font-bold text-orange-600">
          <span className="block text-2xl">+</span>
          {value.categoryServiceIds.length + 1}. Hizmet grubunu ekle
          {!!value.categoryServiceIds.length && (
            <span className="mt-1 block text-xs font-normal text-slate-500">
              İsteğe bağlı
            </span>
          )}
        </button>
      )}

      {open && (
        <div className="min-w-0 space-y-3 rounded-xl border border-orange-200 p-3">
          <h4 className="text-sm font-bold">
            {editing ? "Hizmeti düzenle" : "Yeni hizmet ekle"}
          </h4>
          <input type="search" value={search}
            onChange={e => setSearch(e.target.value)}
            placeholder="Hizmet veya iş adı yazın..."
            className={field} />

          {search.trim().length >= 2 && (
            <div className="max-h-48 overflow-y-auto rounded-lg border">
              {results.map(({ category: c, service: s }) => (
                <button key={s.id} type="button" onClick={() => choose(c, s)}
                  className="block w-full border-b p-3 text-left text-sm hover:bg-orange-50">
                  <span className="block font-semibold">{s.name}</span>
                  <span className="text-xs text-slate-500">{c.name}</span>
                </button>
              ))}
              {!results.length && <p className="p-3 text-sm">Sonuç bulunamadı.</p>}
            </div>
          )}

          <label className="block text-sm font-medium">
            A — Ana kategori
            <select value={categoryId} className={field}
              onChange={e => {
                setCategoryId(e.target.value);
                setServiceId("");
                setWorks([]);
                setSearch("");
                setError("");
              }}>
              <option value="">Kategori seçin</option>
              {categories.map(c => <option key={c.id} value={c.id}>{c.name}</option>)}
            </select>
          </label>

          <label className="block text-sm font-medium">
            B — Hizmet grubu
            <select value={serviceId} disabled={!category} className={field}
              onChange={e => {
                const s = category?.services.find(x => x.id === e.target.value);
                if (category && s) choose(category, s);
                else { setServiceId(""); setWorks([]); }
              }}>
              <option value="">Hizmet grubu seçin</option>
              {category?.services.map(s => (
                <option key={s.id} value={s.id}
                  disabled={value.categoryServiceIds.includes(s.id) && s.id !== editing}>
                  {s.name}
                </option>
              ))}
            </select>
          </label>

          {service && (
            <div>
              <div className="mb-2 flex justify-between gap-2 text-sm font-bold">
                <span>C — Yaptığınız işler</span>
                <span className="text-orange-600">{works.length}/{workLimit ?? "Sınırsız"}</span>
              </div>
              <div className="max-h-64 space-y-1 overflow-y-auto rounded-xl border p-2">
                {service.works.map(w => {
                  const checked = works.includes(w.id);
                  const disabled = !checked && workLimit !== null && works.length >= workLimit;
                  return (
                    <label key={w.id}
                      className={`flex min-h-12 items-center gap-3 rounded-lg p-2 text-sm ${checked ? "bg-orange-50" : disabled ? "opacity-40" : ""}`}>
                      <input type="checkbox" checked={checked} disabled={disabled}
                        className="size-5 shrink-0 accent-orange-600"
                        onChange={() => setWorks(current =>
                          current.includes(w.id)
                            ? current.filter(id => id !== w.id)
                            : workLimit !== null && current.length >= workLimit
                              ? current : [...current, w.id]
                        )} />
                      {w.name}
                    </label>
                  );
                })}
                {!service.works.length && <p className="p-2 text-sm">Bu grupta kayıtlı iş bulunmuyor.</p>}
              </div>
            </div>
          )}

          {error && <p className="rounded-lg bg-red-50 p-3 text-sm text-red-600">{error}</p>}

          <p className="text-xs text-slate-500">
            Seçimleriniz kaydetme butonuna basana kadar hizmet hakkınızı kullanmaz.
          </p>

          <div className="flex gap-2">
            <button type="button" onClick={close}
              className="flex-1 rounded-xl border py-3 text-sm font-semibold">
              Vazgeç
            </button>
            <button type="button" onClick={save}
              disabled={!service || !works.length}
              className="flex-[2] rounded-xl bg-orange-600 px-2 py-3 text-sm font-bold text-white disabled:opacity-40">
              {editing ? "Değişiklikleri kaydet" : "Hizmeti ekle"}
            </button>
          </div>
        </div>
      )}
    </div>
  );
}
