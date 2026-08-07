import { useEffect, useRef, useState } from 'react';
import { Box, Typography, Paper, TextField, Button, IconButton } from '@mui/material';
import EditIcon from '@mui/icons-material/Edit';
import SaveIcon from '@mui/icons-material/Save';
import CancelIcon from '@mui/icons-material/Cancel';
import MyLocationIcon from '@mui/icons-material/MyLocation';
import L from 'leaflet';
import 'leaflet/dist/leaflet.css';

interface GpsMapProps {
  latitude?: number | null;
  longitude?: number | null;
  altitude?: number | null;
  timestamp?: string;
  deviceName?: string;
  deviceId: string;
  onGpsSaved?: () => void;
}

export default function GpsMap({ latitude, longitude, altitude, timestamp, deviceId, onGpsSaved }: GpsMapProps) {
  const mapRef = useRef<HTMLDivElement>(null);
  const mapInstance = useRef<L.Map | null>(null);
  const markerRef = useRef<L.Marker | null>(null);
  const [editing, setEditing] = useState(false);
  const [lat, setLat] = useState(latitude?.toString() || '');
  const [lon, setLon] = useState(longitude?.toString() || '');
  const [alt, setAlt] = useState(altitude?.toString() || '');
  const [saving, setSaving] = useState(false);

  const hasGps = latitude != null && longitude != null;

  useEffect(() => {
    if (!mapRef.current || mapInstance.current || !hasGps) return;

    mapInstance.current = L.map(mapRef.current, {
      center: [latitude!, longitude!],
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
      html: `<div style="width:20px;height:20px;background:#22c55e;border:3px solid #fff;border-radius:50%;box-shadow:0 2px 8px rgba(0,0,0,0.4);"></div>`,
      iconSize: [20, 20],
      iconAnchor: [10, 10],
    });

    markerRef.current = L.marker([latitude!, longitude!], { icon }).addTo(mapInstance.current);

    return () => { mapInstance.current?.remove(); mapInstance.current = null; };
  }, [hasGps]);

  useEffect(() => {
    if (!mapInstance.current || !markerRef.current || !hasGps) return;
    mapInstance.current.setView([latitude!, longitude!], mapInstance.current.getZoom());
    markerRef.current.setLatLng([latitude!, longitude!]);
  }, [latitude, longitude, hasGps]);

  useEffect(() => {
    setLat(latitude?.toString() || '');
    setLon(longitude?.toString() || '');
    setAlt(altitude?.toString() || '');
  }, [latitude, longitude, altitude, editing]);

  const handleSave = async () => {
    const latNum = parseFloat(lat);
    const lonNum = parseFloat(lon);
    if (isNaN(latNum) || isNaN(lonNum)) return;
    if (latNum < -90 || latNum > 90 || lonNum < -180 || lonNum > 180) return;

    setSaving(true);
    try {
      await fetch(`/api/devices/${deviceId}/gps`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${localStorage.getItem('etop_token')}` },
        body: JSON.stringify({ latitude: latNum, longitude: lonNum, altitude: alt ? parseFloat(alt) : null }),
      });
      setEditing(false);
      onGpsSaved?.();
    } finally {
      setSaving(false);
    }
  };

  return (
    <Paper elevation={0} sx={{ p: { xs: 1.5, sm: 2 }, border: '1px solid', borderColor: 'divider', borderRadius: 3, background: 'background.paper' }}>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 1 }}>
        <Typography variant="h6" sx={{ fontWeight: 600, fontSize: { xs: '0.85rem', sm: '1.05rem' }, display: 'flex', alignItems: 'center', gap: 1 }}>
          📍 GPS Location
        </Typography>
        {!editing && (
          <IconButton size="small" onClick={() => setEditing(true)} sx={{ border: '1px solid', borderColor: 'divider', borderRadius: 1.5 }}>
            <EditIcon sx={{ fontSize: '1rem' }} />
          </IconButton>
        )}
      </Box>

      {hasGps && !editing && (
        <>
          <Box ref={mapRef} sx={{ height: { xs: 200, sm: 280 }, borderRadius: 2, overflow: 'hidden', border: '1px solid', borderColor: 'divider', '& .gps-marker': { background: 'transparent' } }} />
          <Box sx={{ mt: 1, display: 'flex', gap: 2, flexWrap: 'wrap' }}>
            <Typography variant="caption" color="text.secondary" sx={{ fontSize: '0.7rem' }}>Lat: {latitude!.toFixed(6)}</Typography>
            <Typography variant="caption" color="text.secondary" sx={{ fontSize: '0.7rem' }}>Lon: {longitude!.toFixed(6)}</Typography>
            {altitude != null && <Typography variant="caption" color="text.secondary" sx={{ fontSize: '0.7rem' }}>Alt: {altitude!.toFixed(1)}m</Typography>}
            {timestamp && <Typography variant="caption" color="text.secondary" sx={{ fontSize: '0.7rem' }}>Updated: {new Date(timestamp).toLocaleString()}</Typography>}
          </Box>
        </>
      )}

      {(editing || !hasGps) && (
        <Box sx={{ mt: 1 }}>
          {!hasGps && !editing && (
            <Typography variant="body2" color="text.secondary" sx={{ mb: 1.5, fontSize: '0.8rem' }}>
              No GPS data available. Enter coordinates manually:
            </Typography>
          )}
          <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap', alignItems: 'center' }}>
            <TextField size="small" label="Latitude" value={lat} onChange={e => setLat(e.target.value)} placeholder="-33.8688"
              sx={{ flex: '1 1 120px', '& .MuiInputBase-input': { fontSize: '0.8rem' } }} />
            <TextField size="small" label="Longitude" value={lon} onChange={e => setLon(e.target.value)} placeholder="151.2093"
              sx={{ flex: '1 1 120px', '& .MuiInputBase-input': { fontSize: '0.8rem' } }} />
            <TextField size="small" label="Alt (m)" value={alt} onChange={e => setAlt(e.target.value)} placeholder="50"
              sx={{ flex: '0 1 80px', '& .MuiInputBase-input': { fontSize: '0.8rem' } }} />
            <Box sx={{ display: 'flex', gap: 0.5 }}>
              <Button size="small" variant="contained" startIcon={<SaveIcon />} onClick={handleSave} disabled={saving}
                sx={{ fontSize: '0.7rem', borderRadius: 1.5, textTransform: 'none' }}>
                {saving ? 'Saving...' : 'Save'}
              </Button>
              {editing && (
                <Button size="small" variant="outlined" startIcon={<CancelIcon />} onClick={() => setEditing(false)}
                  sx={{ fontSize: '0.7rem', borderRadius: 1.5, textTransform: 'none' }}>
                  Cancel
                </Button>
              )}
            </Box>
          </Box>
        </Box>
      )}
    </Paper>
  );
}
