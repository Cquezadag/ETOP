import { useEffect, useRef } from 'react';
import { Box, Typography, Paper } from '@mui/material';
import L from 'leaflet';
import 'leaflet/dist/leaflet.css';

interface GpsMapProps {
  latitude: number;
  longitude: number;
  altitude?: number;
  timestamp?: string;
  deviceName?: string;
}

export default function GpsMap({ latitude, longitude, altitude, timestamp, deviceName }: GpsMapProps) {
  const mapRef = useRef<HTMLDivElement>(null);
  const mapInstance = useRef<L.Map | null>(null);
  const markerRef = useRef<L.Marker | null>(null);

  useEffect(() => {
    if (!mapRef.current || mapInstance.current) return;

    mapInstance.current = L.map(mapRef.current, {
      center: [latitude, longitude],
      zoom: 13,
      zoomControl: true,
      attributionControl: true,
    });

    L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
      attribution: '&copy; OpenStreetMap',
      maxZoom: 19,
    }).addTo(mapInstance.current);

    const icon = L.divIcon({
      className: 'gps-marker',
      html: `<div style="
        width: 20px; height: 20px;
        background: #22c55e;
        border: 3px solid #fff;
        border-radius: 50%;
        box-shadow: 0 2px 8px rgba(0,0,0,0.4);
      "></div>`,
      iconSize: [20, 20],
      iconAnchor: [10, 10],
    });

    markerRef.current = L.marker([latitude, longitude], { icon }).addTo(mapInstance.current);

    return () => {
      mapInstance.current?.remove();
      mapInstance.current = null;
    };
  }, []);

  useEffect(() => {
    if (!mapInstance.current || !markerRef.current) return;
    mapInstance.current.setView([latitude, longitude], mapInstance.current.getZoom());
    markerRef.current.setLatLng([latitude, longitude]);
  }, [latitude, longitude]);

  return (
    <Paper elevation={0} sx={{ p: { xs: 1.5, sm: 2 }, border: '1px solid', borderColor: 'divider', borderRadius: 3, background: 'background.paper' }}>
      <Typography variant="h6" sx={{ mb: 1, fontWeight: 600, fontSize: { xs: '0.85rem', sm: '1.05rem' }, display: 'flex', alignItems: 'center', gap: 1 }}>
        📍 GPS Location
      </Typography>
      <Box
        ref={mapRef}
        sx={{
          height: { xs: 200, sm: 280 },
          borderRadius: 2,
          overflow: 'hidden',
          border: '1px solid',
          borderColor: 'divider',
          '& .gps-marker': { background: 'transparent' },
        }}
      />
      <Box sx={{ mt: 1, display: 'flex', gap: 2, flexWrap: 'wrap' }}>
        <Typography variant="caption" color="text.secondary" sx={{ fontSize: '0.7rem' }}>
          Lat: {latitude.toFixed(6)}
        </Typography>
        <Typography variant="caption" color="text.secondary" sx={{ fontSize: '0.7rem' }}>
          Lon: {longitude.toFixed(6)}
        </Typography>
        {altitude != null && (
          <Typography variant="caption" color="text.secondary" sx={{ fontSize: '0.7rem' }}>
            Alt: {altitude.toFixed(1)}m
          </Typography>
        )}
        {timestamp && (
          <Typography variant="caption" color="text.secondary" sx={{ fontSize: '0.7rem' }}>
            Updated: {new Date(timestamp).toLocaleString()}
          </Typography>
        )}
      </Box>
    </Paper>
  );
}
