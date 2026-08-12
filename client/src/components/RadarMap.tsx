import { useEffect, useState, useRef } from 'react';
import { Box, Typography, GlobalStyles } from '@mui/material';
import { MapContainer, TileLayer, Marker, Tooltip, useMap } from 'react-leaflet';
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
  deviceTelemetry?: { rssi?: number; ber?: number };
}

const formatDuration = (seconds: number) => {
  const m = Math.floor(seconds / 60);
  const s = seconds % 60;
  return `${m.toString().padStart(2, '0')}:${s.toString().padStart(2, '0')}`;
};

function MapUpdater({ activeCall, devices, defaultCenter, defaultZoom }: any) {
  const map = useMap();
  const lastActiveCallRef = useRef<string | null>(null);
  const lastSingleDeviceRef = useRef<string | null>(null);
  const hasInitializedRef = useRef(false);

  useEffect(() => {
    try {
      // 1. If there's an active call and we haven't centered on it yet
      if (activeCall?.isActive && activeCall?.deviceId) {
        if (lastActiveCallRef.current !== activeCall.deviceId) {
          const callDevice = devices.find((d: any) => d.id === activeCall.deviceId);
          if (callDevice && typeof callDevice.lat === 'number' && typeof callDevice.lng === 'number' && !isNaN(callDevice.lat) && !isNaN(callDevice.lng) && callDevice.lat !== 0 && callDevice.lng !== 0) {
            map.flyTo([callDevice.lat, callDevice.lng], 12, { animate: true, duration: 1.5 });
            lastActiveCallRef.current = activeCall.deviceId;
            hasInitializedRef.current = true;
          }
        }
      } 
      // 2. If call ends, clear the ref
      else {
        lastActiveCallRef.current = null;
        
        // 3. If there is exactly one device, center on it once
        const validDevice = devices.find((d: any) => typeof d.lat === 'number' && typeof d.lng === 'number' && !isNaN(d.lat) && !isNaN(d.lng) && d.lat !== 0 && d.lng !== 0);
        if (validDevice) {
          if (lastSingleDeviceRef.current !== validDevice.id) {
            map.setView([validDevice.lat, validDevice.lng], defaultZoom || 10);
            lastSingleDeviceRef.current = validDevice.id;
            hasInitializedRef.current = true;
          }
        } 
        // 4. Default initialization center (if no call and not single device)
        else if (!hasInitializedRef.current && defaultCenter && Array.isArray(defaultCenter) && defaultCenter.length === 2 && !isNaN(defaultCenter[0]) && !isNaN(defaultCenter[1])) {
          map.setView(defaultCenter as [number, number], defaultZoom || 2);
          hasInitializedRef.current = true;
        }
      }
    } catch (e) {
      // Silently ignore Leaflet LatLng errors
    }
  }, [activeCall?.isActive, activeCall?.deviceId, devices, map, defaultCenter, defaultZoom]);

  return null;
}

export default function RadarMap({ devices, activeCall, height = 300, zoom = 2, center = [0, 0], deviceTelemetry }: RadarMapProps) {
  const [elapsed, setElapsed] = useState(activeCall?.elapsedSeconds || 0);

  useEffect(() => {
    let interval: any;
    if (activeCall?.isActive) {
      setElapsed(activeCall.elapsedSeconds || 0);
      interval = setInterval(() => setElapsed((prev: number) => prev + 1), 1000);
    } else {
      setElapsed(0);
    }
    return () => clearInterval(interval);
  }, [activeCall?.isActive, activeCall?.elapsedSeconds]);

  const getCustomIcon = (status: string, isCalling: boolean = false) => {
    let color = '#9e9e9e'; 
    if (isCalling) color = '#d946ef'; 
    else if (status === 'Online') color = '#22c55e'; 
    else if (status === 'Warning') color = '#f59e0b'; 
    else if (status === 'Maintenance') color = '#3b82f6'; 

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
    <Box sx={{ height, width: '100%', bgcolor: '#0b0f19', borderRadius: 2, overflow: 'hidden', position: 'relative' }}>
      <GlobalStyles styles={{
        '.premium-tooltip': {
          background: 'rgba(11, 15, 25, 0.9) !important',
          backdropFilter: 'blur(10px)',
          border: '1px solid rgba(255, 255, 255, 0.1) !important',
          borderRadius: '12px !important',
          color: '#ffffff !important',
          padding: '12px !important',
          boxShadow: '0 8px 32px rgba(0,0,0,0.5) !important'
        },
        '.premium-tooltip::before': {
          display: 'none !important' // Remove default triangle
        }
      }} />
      <MapContainer center={center} zoom={zoom} style={{ height: '100%', width: '100%', zIndex: 0 }} zoomControl={true}>
        <TileLayer
          url="https://{s}.basemaps.cartocdn.com/dark_all/{z}/{x}/{y}{r}.png"
          attribution='&copy; <a href="https://carto.com/">CARTO</a>'
        />
        <MapUpdater activeCall={activeCall} devices={devices} defaultCenter={center} defaultZoom={zoom} />
        
        {devices.filter((d: any) => d.lat != null && d.lng != null && typeof d.lat === 'number' && typeof d.lng === 'number' && !isNaN(d.lat) && !isNaN(d.lng) && d.lat !== 0 && d.lng !== 0).map((d: any) => {
          const isCalling = activeCall?.isActive && activeCall?.deviceId === d.id;
          
          return (
            <Marker key={d.id} position={[d.lat, d.lng]} icon={getCustomIcon(d.status, isCalling)}>
              <Tooltip direction="top" offset={[0, -15]} opacity={1} className="premium-tooltip">
                <Box sx={{ minWidth: 200 }}>
                  <Typography variant="subtitle2" sx={{ fontWeight: 800 }}>{d.deviceName}</Typography>
                  <Typography variant="caption" color="text.secondary" sx={{ display: 'block' }}>{d.status}</Typography>
                  
                  {/* Device Identity */}
                  {(d.phoneImei || d.phoneImsi || d.networkOperator) && (
                    <Box sx={{ mt: 1, mb: 1, p: 0.5, bgcolor: 'rgba(255,255,255,0.05)', borderRadius: 1 }}>
                      {d.phoneImei && <Typography variant="caption" sx={{ display: 'block', fontSize: '0.65rem' }}>IMEI: {d.phoneImei}</Typography>}
                      {d.phoneImsi && <Typography variant="caption" sx={{ display: 'block', fontSize: '0.65rem' }}>IMSI: {d.phoneImsi}</Typography>}
                      {d.networkOperator && <Typography variant="caption" sx={{ display: 'block', fontSize: '0.65rem' }}>Red: {d.networkOperator}</Typography>}
                    </Box>
                  )}

                  {/* Signal Metrics */}
                  {deviceTelemetry && (
                    <Box sx={{ display: 'flex', gap: 1, mb: 1 }}>
                      {deviceTelemetry.rssi !== undefined && (
                        <Typography variant="caption" sx={{ fontSize: '0.65rem', color: deviceTelemetry.rssi >= 15 ? '#22c55e' : deviceTelemetry.rssi >= 5 ? '#f59e0b' : '#ef4444' }}>
                          📶 RSSI: {deviceTelemetry.rssi}
                        </Typography>
                      )}
                      {deviceTelemetry.ber !== undefined && (
                        <Typography variant="caption" sx={{ fontSize: '0.65rem', color: deviceTelemetry.ber === 0 ? '#22c55e' : deviceTelemetry.ber < 5 ? '#f59e0b' : '#ef4444' }}>
                          📊 BER: {deviceTelemetry.ber}%
                        </Typography>
                      )}
                    </Box>
                  )}

                  {/* Active Call Info */}
                  {isCalling && activeCall && (
                    <Box sx={{ mt: 1, p: 1, bgcolor: 'rgba(217, 70, 239, 0.1)', border: '1px solid #d946ef', borderRadius: 1 }}>
                      <Typography variant="caption" sx={{ color: '#d946ef', fontWeight: 700, display: 'flex', alignItems: 'center', gap: 0.5 }}>
                        <PhoneInTalkIcon sx={{ fontSize: 14 }} /> LLAMADA ACTIVA
                      </Typography>
                      <Typography variant="caption" sx={{ color: '#d946ef', display: 'block', fontSize: '0.65rem' }}>
                        📞 {activeCall.phoneNumber || 'Desconocido'}
                      </Typography>
                      <Typography variant="caption" sx={{ color: '#d946ef', display: 'flex', alignItems: 'center', gap: 0.5, fontSize: '0.65rem' }}>
                        <AccessTimeIcon sx={{ fontSize: 12 }} /> {formatDuration(elapsed)}
                      </Typography>
                    </Box>
                  )}
                </Box>
              </Tooltip>
            </Marker>
          );
        })}
      </MapContainer>
    </Box>
  );
}
