'use client';

import { useEffect, useRef } from 'react';
import 'leaflet/dist/leaflet.css';
import L from 'leaflet';
import type { DriverLocation } from '@/lib/types';

interface Props {
  driver?: DriverLocation | null;
  destination?: { latitude: number; longitude: number } | null;
}

/**
 * Leaflet + OpenStreetMap tiles (free, no API key). This file is loaded LAZILY
 * (next/dynamic, ssr:false) → Leaflet's ~150 KB never ships until a map is on screen.
 * The marker is MOVED on each GPS update; the map is never re-created.
 */
export default function DriverMap({ driver, destination }: Props) {
  const containerRef = useRef<HTMLDivElement>(null);
  const mapRef = useRef<L.Map | null>(null);
  const driverMarker = useRef<L.CircleMarker | null>(null);

  // Create the map once.
  useEffect(() => {
    if (!containerRef.current || mapRef.current) return;

    const center: L.LatLngExpression = destination
      ? [destination.latitude, destination.longitude]
      : driver
        ? [driver.latitude, driver.longitude]
        : [30.0444, 31.2357];

    const map = L.map(containerRef.current, { zoomControl: true }).setView(center, 14);
    L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
      attribution: '&copy; OpenStreetMap contributors',
      maxZoom: 19,
    }).addTo(map);

    if (destination) {
      L.circleMarker([destination.latitude, destination.longitude], { radius: 8, color: '#16a34a' })
        .bindTooltip('Delivery address')
        .addTo(map);
    }

    mapRef.current = map;
    return () => {
      map.remove();
      mapRef.current = null;
      driverMarker.current = null;
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  // Move (or create) the driver marker when a new point arrives.
  useEffect(() => {
    const map = mapRef.current;
    if (!map || !driver) return;

    const point: L.LatLngExpression = [driver.latitude, driver.longitude];
    if (driverMarker.current) {
      driverMarker.current.setLatLng(point);
    } else {
      driverMarker.current = L.circleMarker(point, { radius: 10, color: '#dc2626', fillOpacity: 0.9 })
        .bindTooltip('Your driver')
        .addTo(map);
    }
    map.panTo(point, { animate: true });
  }, [driver]);

  return <div ref={containerRef} className="map" aria-label="Driver location map" />;
}
