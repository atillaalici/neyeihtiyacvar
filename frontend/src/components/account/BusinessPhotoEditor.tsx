"use client";

import { useCallback, useEffect, useRef, useState } from "react";

type Props = {
  file: File;
  onCancel: () => void;
  onSave: (file: File) => void;
};

const WIDTH = 1200;
const HEIGHT = 800;
const MAX_BYTES = 5 * 1024 * 1024;

type Position = { x: number; y: number };

export default function BusinessPhotoEditor({ file, onCancel, onSave }: Props) {
  const canvasRef = useRef<HTMLCanvasElement>(null);
  const imageRef = useRef<HTMLImageElement | null>(null);
  const dragRef = useRef<{ pointerId: number; clientX: number; clientY: number } | null>(null);
  const [zoom, setZoom] = useState(1);
  const [position, setPosition] = useState<Position>({ x: 0, y: 0 });
  const [ready, setReady] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");

  const [previousFile, setPreviousFile] = useState(file);

  if (previousFile !== file) {
    setPreviousFile(file);
    setReady(false);
    setError("");
    setZoom(1);
    setPosition({ x: 0, y: 0 });
  }


  const bounds = useCallback((value: number) => {
    const image = imageRef.current;
    if (!image) return { x: 0, y: 0 };
    const baseScale = Math.max(WIDTH / image.naturalWidth, HEIGHT / image.naturalHeight);
    const width = image.naturalWidth * baseScale * value;
    const height = image.naturalHeight * baseScale * value;
    return { x: Math.max(0, (width - WIDTH) / 2), y: Math.max(0, (height - HEIGHT) / 2) };
  }, []);

  useEffect(() => {
    let active = true;
    const reader = new FileReader();
    const image = new Image();
    image.onload = () => {
      if (!active) return;
      imageRef.current = image;
      setReady(true);
    };
    image.onerror = () => {
      if (active) setError("Fotoğraf açılamadı.");
    };
    reader.onload = () => {
      if (!active) return;

      if (typeof reader.result !== "string") {
        setError("Fotoğraf okunamadı.");
        return;
      }

      image.src = reader.result;
    };

    reader.onerror = () => {
      if (active) setError("Fotoğraf okunamadı.");
    };

    reader.readAsDataURL(file);

    return () => {
      active = false;
      reader.onload = null;
      reader.onerror = null;
      image.onload = null;
      image.onerror = null;

      if (reader.readyState === FileReader.LOADING)
        reader.abort();

      imageRef.current = null;
    };
  }, [file]);

  useEffect(() => {
    const canvas = canvasRef.current;
    const image = imageRef.current;
    if (!canvas || !image || !ready) return;
    const context = canvas.getContext("2d");
    if (!context) return;
    const scale = Math.max(WIDTH / image.naturalWidth, HEIGHT / image.naturalHeight) * zoom;
    const drawWidth = image.naturalWidth * scale;
    const drawHeight = image.naturalHeight * scale;
    const limit = bounds(zoom);
    const x = (WIDTH - drawWidth) / 2 + Math.max(-limit.x, Math.min(limit.x, position.x));
    const y = (HEIGHT - drawHeight) / 2 + Math.max(-limit.y, Math.min(limit.y, position.y));
    context.clearRect(0, 0, WIDTH, HEIGHT);
    context.drawImage(image, x, y, drawWidth, drawHeight);
  }, [bounds, position, ready, zoom]);

  function changeZoom(next: number) {
    const value = Math.max(0.5, Math.min(1.5, Math.round(next * 100) / 100));
    const limit = bounds(value);
    setZoom(value);
    setPosition(current => ({
      x: Math.max(-limit.x, Math.min(limit.x, current.x)),
      y: Math.max(-limit.y, Math.min(limit.y, current.y)),
    }));
  }

  function onPointerDown(event: React.PointerEvent<HTMLCanvasElement>) {
    if (!ready || busy) return;
    event.currentTarget.setPointerCapture(event.pointerId);
    dragRef.current = { pointerId: event.pointerId, clientX: event.clientX, clientY: event.clientY };
  }

  function onPointerMove(event: React.PointerEvent<HTMLCanvasElement>) {
    const previous = dragRef.current;
    if (!previous || previous.pointerId !== event.pointerId || !ready || busy) return;
    const rect = event.currentTarget.getBoundingClientRect();
    if (!rect.width || !rect.height) return;
    const dx = (event.clientX - previous.clientX) * WIDTH / rect.width;
    const dy = (event.clientY - previous.clientY) * HEIGHT / rect.height;
    dragRef.current = { pointerId: event.pointerId, clientX: event.clientX, clientY: event.clientY };
    const limit = bounds(zoom);
    setPosition(current => ({
      x: Math.max(-limit.x, Math.min(limit.x, current.x + dx)),
      y: Math.max(-limit.y, Math.min(limit.y, current.y + dy)),
    }));
  }

  function stopDrag(event: React.PointerEvent<HTMLCanvasElement>) {
    if (dragRef.current?.pointerId !== event.pointerId) return;
    dragRef.current = null;
    if (event.currentTarget.hasPointerCapture(event.pointerId)) {
      event.currentTarget.releasePointerCapture(event.pointerId);
    }
  }

  async function save() {
    const canvas = canvasRef.current;
    if (!canvas || !ready || busy) return;
    setBusy(true);
    setError("");
    try {
      const blob = await new Promise<Blob>((resolve, reject) => {
        canvas.toBlob(result => result ? resolve(result) : reject(new Error("Fotoğraf oluşturulamadı.")), "image/jpeg", 0.9);
      });
      if (blob.size > MAX_BYTES) throw new Error("Düzenlenen fotoğraf 5 MB sınırını aşıyor.");
      const name = file.name.replace(/\.[^.]+$/, "") + "-duzenlenmis.jpg";
      onSave(new File([blob], name, { type: "image/jpeg" }));
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : "Fotoğraf düzenlenemedi.");
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="mt-3 rounded-2xl border bg-white p-4 shadow-sm">
      <h3 className="mb-1 font-bold">Fotoğrafı Düzenle</h3>
      <p className="mb-3 text-sm text-slate-600">Fotoğrafı basılı tutup sürükleyerek konumlandırın.</p>
      <canvas
        ref={canvasRef}
        width={WIDTH}
        height={HEIGHT}
        onPointerDown={onPointerDown}
        onPointerMove={onPointerMove}
        onPointerUp={stopDrag}
        onPointerCancel={stopDrag}
        onLostPointerCapture={() => { dragRef.current = null; }}
        onWheel={event => {
          if (!ready || busy) return;
          event.preventDefault();
          changeZoom(zoom + (event.deltaY < 0 ? 0.1 : -0.1));
        }}
        className="aspect-[3/2] w-full cursor-grab touch-none rounded-xl bg-slate-100 active:cursor-grabbing"
        aria-label="Sürükleyerek fotoğrafı konumlandırın"
      />
      <label className="mt-4 block text-sm">
        Yakınlaştırma: {zoom.toFixed(1)}x
        <input type="range" min="0.5" max="1.5" step="0.1" value={zoom}
          onChange={event => changeZoom(Number(event.target.value))}
          disabled={!ready || busy} className="mt-2 w-full" />
      </label>
      {error && <p role="alert" className="mt-3 text-sm text-red-600">{error}</p>}
      <div className="mt-4 flex flex-wrap justify-end gap-2">
        <button type="button" onClick={onCancel} disabled={busy}
          className="rounded-lg border px-4 py-2 text-sm">Vazgeç</button>
        <button type="button" onClick={() => { changeZoom(1); setPosition({ x: 0, y: 0 }); }}
          disabled={busy || !ready} className="rounded-lg border px-4 py-2 text-sm">Konumu Sıfırla</button>
        <button type="button" onClick={() => void save()} disabled={busy || !ready}
          className="rounded-lg bg-orange-500 px-4 py-2 text-sm font-bold text-white disabled:opacity-50">
          {busy ? "Hazırlanıyor..." : "Kırpmayı Onayla"}
        </button>
      </div>
    </div>
  );
}
