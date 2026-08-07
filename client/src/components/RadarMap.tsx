import { useEffect, useState } from 'react';
import { Box, Typography } from '@mui/material';
import { MapContainer, TileLayer, Marker, Popup, useMap } from 'react-leaflet';
import 'leaflet/dist/leaflet.css';
import L from 'leaflet';
import PhoneInTalkIcon from '@mui/icons-material/PhoneInTalk';
import AccessTimeIcon from '@mui/icons-material/AccessTime';

interface RadarMapProps {
  devices: any[];
  activeCall?: any;
  height?: number | string;
  zoom?: number;
  center?: [number, number];
}

// Helper to format seconds to MM:SS
const formatDuration = (seconds: number) => {
  const m = Math.floor(seconds / 60);
  const s = seconds % 60;
  return `${m.toString().padStart(2, '0')}:${s.toString().padStart(2, '0')}`;
};

// Component to dynamically adjust map center/zoom based on active call or single device
function MapUpdater({ activeCall, devices, defaultCenter, defaultZoom }: any) {
  const map = useMap();

  useEffect(() => {
    if (activeCall?.isActive && activeCall?.deviceId) {
      const callDevice = devices.find((d: any) => d.id === activeCall.deviceId);
      if (callDevice && callDevice.lat && callDevice.lng) {
        map.flyTo([callDevice.lat, callDevice.lng], 6, { animate: true, duration: 1.5 });
      }
    } else if (devices.length === 1 && devices[0].lat && devices[0].lng) {
        map.setView([devices[0].lat, devices[0].lng], defaultZoom || 10);
    } else if (defaultCenter) {
      map.setView(defaultCenter, defaultZoom || 2);
    }
  }, [activeCall, devices, map, defaultCenter, defaultZoom]);

  return null;
}

export default function RadarMap({ devices, activeCall, height = 300, zoom = 2, center = [0, 0] }: RadarMapProps) {
  const [elapsed, setElapsed] = useState(activeCall?.elapsedSeconds || 0);

  // Timer for active call
  useEffect(() => {
    let interval: any;
    if (activeCall?.isActive) {
      setElapsed(activeCall.elapsedSeconds || 0);
      interval = setInterval(() => setElapsed((prev: number) => prev + 1), 1000);
    } else {
      setElapsed(0);
    }
    return () => clearInterval(interval);
  }, [activeCall]);

  const getCustomIcon = (status: string, isCalling: boolean = false) => {
    let color = '#9e9e9e'; // default offline
    if (isCalling) color = '#d946ef'; // Fuchsia/Purple for active call
    else if (status === 'Online') color = '#22c55e'; // Green
    else if (status === 'Warning') color = '#f59e0b'; // Orange
    else if (status === 'Maintenance') color = '#3b82f6'; // Blue

    const htmlString = isCalling
      ? `<div style="width:24px;height:24px;background:${color};border:3px solid #fff;border-radius:50%;box-shadow:0 0 15px ${color}; animation: pulse 1.5s infinite;">
           <style>
             @keyframes pulse {
               0% { box-shadow: 0 0 0 0 rgba(217, 70, 239, 0.7); }
               70% { box-shadow: 0 0 0 15px rgba(217, 70, 239, 0); }
               100% { box-shadow: 0 0 0 0 rgba(217, 70, 239, 0); }
             }
           </style>
         </div>`
      : `<div style="width:16px;height:16px;background:${color};border:2px solid #fff;border-radius:50%;box-shadow:0 2px 8px rgba(0,0,0,0.5);"></div>`;

    return L.divIcon({
      className: 'custom-marker',
      html: htmlString,
      iconSize: isCalling ? [24, 24] : [16, 16],
      iconAnchor: isCalling ? [12, 12] : [8, 8],
    });
  };

  return (
    <Box sx={{ height, width: '100%', bgcolor: '#0b0f19', borderRadius: 2, overflow: 'hidden' }}>
      <MapContainer center={center} zoom={zoom} style={{ height: '100%', width: '100%', zIndex: 0 }} zoomControl={false}>
        <TileLayer
          url="https://{s}.basemaps.cartocdn.com/dark_all/{z}/{x}/{y}{r}.png"
          attribution='&copy; <a href="https://carto.com/">CARTO</a>'
        />
        <MapUpdater activeCall={activeCall} devices={devices} defaultCenter={center} defaultZoom={zoom} />
        
        {devices.map((d: any) => {
          const isCalling = activeCall?.isActive && activeCall?.deviceId === d.id;
          
          return (
            <Marker key={d.id} position={[d.lat, d.lng]} icon={getCustomIcon(d.status, isCalling)}>
              <Popup>
                <Box sx={{ minWidth: 150 }}>
                  <Typography variant="subtitle2" sx={{ fontWeight: 800 }}>{d.deviceName}</Typography>
                  <Typography variant="body2" color="text.secondary" sx={{ mb: 1 }}>{d.status}</Typography>
                  
                  {isCalling && (
                    <Box sx={{ mt: 1, p: 1, bgcolor: 'rgba(217, 70, 239, 0.1)', border: '1px solid #d946ef', borderRadius: 1 }}>
                      <Typography variant="caption" sx={{ color: '#d946ef', fontWeight: 700, display: 'flex', alignItems: 'center', gap: 0.5 }}>
                        <PhoneInTalkIcon sx={{ fontSize: 14 }} /> LLAMADA ACTIVA
                      </Typography>
                      <Typography variant="caption" sx={{ color: '#d946ef', display: 'flex', alignItems: 'center', gap: 0.5 }}>
                        <AccessTimeIcon sx={{ fontSize: 14 }} /> {formatDuration(elapsed)}
                      </Typography>
                    </Box>
                  )}
                </Box>
              </Popup>
            </Marker>
          );
        })}
      </MapContainer>
    </Box>
  );
}
