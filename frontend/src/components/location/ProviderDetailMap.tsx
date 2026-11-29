"use client";

import { useEffect } from "react";
import { MapContainer, Marker, TileLayer, useMap } from "react-leaflet";
import L from "leaflet";
import "leaflet/dist/leaflet.css";

type Props = {
  latitude: number;
  longitude: number;
  businessName: string;
};

const markerIcon = L.divIcon({
  className: "niv-detail-business-marker",
  html: `
    <div style="position:absolute;left:4px;bottom:4px;width:36px;height:36px;background:transparent;border:0;box-shadow:none;">
      <img src="/brand/neyeihtiyacvar-logo.png" alt="" style="width:100%;height:100%;object-fit:contain;border-radius:50%;transform:none;" />
    </div>
  `,
  iconSize: [44, 54],
  iconAnchor: [22, 50],
  popupAnchor: [0, -48],
});

function MapViewport({
  latitude,
  longitude,
}: {
  latitude: number;
  longitude: number;
}) {
  const map = useMap();

  useEffect(() => {
    map.setView([latitude, longitude], 16, { animate: false });

    const timer = window.setTimeout(() => {
      map.invalidateSize();
    }, 0);

    return () => window.clearTimeout(timer);
  }, [map, latitude, longitude]);

  return null;
}

export default function ProviderDetailMap({
  latitude,
  longitude,
  businessName,
}: Props) {
  const position: [number, number] = [latitude, longitude];

  return (
    <div className="relative z-0 h-full min-h-[430px] w-full overflow-hidden">
      <MapContainer
        center={position}
        zoom={16}
        scrollWheelZoom
        className="h-full min-h-[430px] w-full"
      >
        <MapViewport latitude={latitude} longitude={longitude} />
        <TileLayer
          attribution="&copy; OpenStreetMap contributors"
          url="https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png"
        />
        <Marker
          position={position}
          icon={markerIcon}
          title={businessName}
        />
      </MapContainer>
    </div>
  );
}
