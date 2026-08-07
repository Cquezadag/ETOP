import React from 'react';
import { useNavigate } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { useAuth } from '../auth/AuthContext';
import { useDashboardSummary, useAlerts, useAlertStats, useAcknowledgeAlert } from '../hooks/useDashboard';
import { useDevices } from '../hooks/useDevices';
import { PieChart, Pie, Cell, ResponsiveContainer, Tooltip as RechartsTooltip, AreaChart, Area, XAxis, YAxis, CartesianGrid } from 'recharts';
import {
  Card,
  CardContent,
  Typography,
  Box,
  List,
  ListItem,
  ListItemText,
  Button,
  Chip,
  LinearProgress,
  Divider,
  alpha,
  useTheme,
  Snackbar,
  Alert,
  Skeleton
} from '@mui/material';

import { motion } from 'framer-motion';
import { MapContainer, TileLayer, Marker, Popup } from 'react-leaflet';
import 'leaflet/dist/leaflet.css';
import L from 'leaflet';

import RouterIcon from '@mui/icons-material/Router';
import CheckCircleIcon from '@mui/icons-material/CheckCircle';
import WarningIcon from '@mui/icons-material/Warning';
import ErrorIcon from '@mui/icons-material/Error';
import BuildIcon from '@mui/icons-material/Build';
import TrendingUpIcon from '@mui/icons-material/TrendingUp';
import NotificationsActiveIcon from '@mui/icons-material/NotificationsActive';
import PieChartIcon from '@mui/icons-material/PieChart';
import SignalCellularAltIcon from '@mui/icons-material/SignalCellularAlt';
import AccessTimeIcon from '@mui/icons-material/AccessTime';
import MapIcon from '@mui/icons-material/Map';

const getCustomIcon = (status: string) => {
  let color = '#10b981';
  if (status === 'Offline') color = '#ef4444';
  if (status === 'Degraded') color = '#f59e0b';
  if (status === 'Maintenance') color = '#0ea5e9';
  
  return L.divIcon({
    className: 'custom-leaflet-marker',
    html: `<div style="background-color: ${color}; width: 14px; height: 14px; border-radius: 50%; border: 2px solid white; box-shadow: 0 0 10px ${color};"></div>`,
    iconSize: [14, 14],
    iconAnchor: [7, 7]
  });
};

const containerVariants: any = {
  hidden: { opacity: 0 },
  show: { opacity: 1, transition: { staggerChildren: 0.1 } }
};

const itemVariants: any = {
  hidden: { opacity: 0, y: 20 },
  show: { opacity: 1, y: 0, transition: { type: 'spring', stiffness: 300, damping: 24 } }
};

const GlassCard = ({ children, sx = {}, onClick }: any) => {
  const theme = useTheme();
  return (
    <Card 
      elevation={0}
      onClick={onClick}
      sx={{ 
        height: '100%', cursor: onClick ? 'pointer' : 'default',
        background: `linear-gradient(135deg, ${alpha(theme.palette.background.paper, 0.8)} 0%, ${alpha(theme.palette.background.paper, 0.4)} 100%)`,
        backdropFilter: 'blur(10px)', border: `1px solid ${alpha(theme.palette.divider, 0.1)}`,
        borderRadius: 3, boxShadow: `0 8px 32px 0 ${alpha(theme.palette.common.black, 0.05)}`,
        transition: 'transform 0.3s ease, box-shadow 0.3s ease',
        '&:hover': { transform: 'translateY(-2px)', boxShadow: `0 12px 40px 0 ${alpha(theme.palette.common.black, 0.08)}` },
        ...sx
      }}
    >
      {children}
    </Card>
  );
};

function DeviceStatusCard({ label, value, color, gradient, icon, onClick, loading }: any) {
  return (
    <GlassCard onClick={onClick}>
      <CardContent sx={{ position: 'relative', overflow: 'hidden', p: { xs: 1, sm: 2 }, '&:last-child': { pb: { xs: 1, sm: 2 } } }}>
        <Box sx={{ position: 'relative', zIndex: 1, display: 'flex', flexDirection: 'column' }}>
          <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', mb: 0.5 }}>
            <Typography variant="body2" color="text.secondary" sx={{ fontWeight: 600, textTransform: 'uppercase', letterSpacing: '0.05em', fontSize: { xs: '0.6rem', sm: '0.7rem' } }}>{label}</Typography>
            <Box sx={{ color: color, display: 'flex', opacity: 0.8, transform: 'scale(0.85)', transformOrigin: 'top right' }}>{icon}</Box>
          </Box>
          {loading ? (
            <Skeleton variant="text" width={60} height={40} />
          ) : (
            <Typography variant="h4" sx={{ fontWeight: 800, color: 'text.primary', lineHeight: 1, fontSize: { xs: '1.25rem', sm: '2.125rem' } }}>{value}</Typography>
          )}
        </Box>
        <Box sx={{ position: 'absolute', right: { xs: -40, sm: -20 }, bottom: { xs: -40, sm: -20 }, width: { xs: 60, sm: 80 }, height: { xs: 60, sm: 80 }, borderRadius: '50%', background: gradient, opacity: 0.15, filter: 'blur(15px)', zIndex: 0 }} />
      </CardContent>
    </GlassCard>
  );
}

function SignalBar({ rssi }: { rssi: number }) {
  const { t } = useTranslation();
  const level = rssi >= 20 ? t('dashboard.levels.excellent') : rssi >= 15 ? t('dashboard.levels.good') : rssi >= 10 ? t('dashboard.levels.fair') : rssi >= 5 ? t('dashboard.levels.poor') : t('dashboard.levels.noSignal');
  const color = rssi >= 15 ? 'success' : rssi >= 5 ? 'warning' : 'error';
  const progressValue = Math.min(100, Math.max(0, (rssi / 30) * 100));
  return (
    <Box sx={{ width: '100%', minWidth: 120 }}>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', mb: 0.5 }}>
        <Typography variant="caption" color="text.secondary" sx={{ fontWeight: 600 }}>{rssi} dBm</Typography>
        <Typography variant="caption" color={`${color}.main`} sx={{ fontWeight: 600 }}>{level}</Typography>
      </Box>
      <LinearProgress variant="determinate" value={progressValue} color={color} sx={{ height: 8, borderRadius: 4 }} />
    </Box>
  );
}

function getSeverityColor(severity: string): any {
  switch (severity) {
    case 'Critical': return 'error';
    case 'High': return 'warning';
    case 'Medium': return 'warning';
    case 'Low': return 'success';
    default: return 'default';
  }
}

const generateTrendData = () => {
  const data = [];
  let val = 50;
  for (let i = 1; i <= 24; i++) {
    val = Math.max(10, Math.min(100, val + (Math.random() * 40 - 20)));
    data.push({ time: `${i}:00`, activity: Math.round(val) });
  }
  return data;
};
const trendData = generateTrendData();

export default function DashboardPage() {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const theme = useTheme();
  const { user } = useAuth();
  
  const { data: summary, isLoading: summaryLoading } = useDashboardSummary();
  const { data: alerts, isLoading: alertsLoading } = useAlerts();
  const { data: stats } = useAlertStats();
  const { data: devicesRes, isLoading: devicesLoading } = useDevices();
  const acknowledgeAlert = useAcknowledgeAlert();

  const [welcomeOpen, setWelcomeOpen] = React.useState(() => !sessionStorage.getItem('welcomed'));
  React.useEffect(() => {
    if (welcomeOpen) {
      sessionStorage.setItem('welcomed', 'true');
      const timer = setTimeout(() => setWelcomeOpen(false), 4000);
      return () => clearTimeout(timer);
    }
  }, [welcomeOpen]);

  const deviceData = [
    { name: t("dashboard.online"), value: summary?.onlineDevices ?? 0, color: theme.palette.success.main },
    { name: t("dashboard.offline"), value: summary?.offlineDevices ?? 0, color: theme.palette.error.main },
    { name: t("dashboard.warning"), value: summary?.warningDevices ?? 0, color: theme.palette.warning.main },
    { name: t("dashboard.maintenance"), value: summary?.maintenanceDevices ?? 0, color: theme.palette.info.main },
  ];

  const devicesWithLoc = Array.isArray(devicesRes) ? devicesRes.filter((d: any) => d.deviceLocation && d.deviceLocation.includes(',')).map((d: any) => {
    try {
      const parts = d.deviceLocation.replace(/[Lat:Lng ]/g, '').split(',');
      const lat = parseFloat(parts[0]);
      const lng = parseFloat(parts[1]);
      if (!isNaN(lat) && !isNaN(lng)) return { ...d, lat, lng };
    } catch(e) {}
    return null;
  }).filter((d: any) => d !== null) || [];

  return (
    <Box sx={{ pb: 4 }} component={motion.div} variants={containerVariants} initial="hidden" animate="show">
      <Snackbar open={welcomeOpen} anchorOrigin={{ vertical: 'top', horizontal: 'center' }} sx={{ mt: { xs: 6, sm: 8 } }}>
        <Alert severity="success" variant="filled" sx={{ borderRadius: 3, fontWeight: 600, boxShadow: '0 8px 32px rgba(0,0,0,0.2)' }}>
          {t('dashboard.welcomeMsg', `Ingreso validado. ¡Bienvenido, ${user?.displayName || 'Admin'}!`)}
        </Alert>
      </Snackbar>

      <Box component={motion.div} variants={itemVariants} sx={{ display: 'grid', gap: { xs: 1, sm: 3 }, gridTemplateColumns: { xs: 'repeat(2, 1fr)', sm: '1fr 1fr', lg: 'repeat(5, 1fr)' }, mb: { xs: 2, sm: 5 }, mt: { xs: 1, sm: 0 } }}>
        <DeviceStatusCard loading={summaryLoading} label={t("dashboard.totalDevices")} value={summary?.totalDevices ?? 0} color={theme.palette.primary.main} gradient="linear-gradient(135deg, #60a5fa, #a78bfa)" icon={<RouterIcon />} onClick={() => navigate('/devices')} />
        <DeviceStatusCard loading={summaryLoading} label={t("dashboard.online")} value={summary?.onlineDevices ?? 0} color={theme.palette.success.main} gradient="linear-gradient(135deg, #34d399, #10b981)" icon={<CheckCircleIcon />} onClick={() => navigate('/devices?status=Online')} />
        <DeviceStatusCard loading={summaryLoading} label={t("dashboard.warning")} value={summary?.warningDevices ?? 0} color={theme.palette.warning.main} gradient="linear-gradient(135deg, #fbbf24, #f59e0b)" icon={<WarningIcon />} onClick={() => navigate('/devices?status=Degraded')} />
        <DeviceStatusCard loading={summaryLoading} label={t("dashboard.offline")} value={summary?.offlineDevices ?? 0} color={theme.palette.error.main} gradient="linear-gradient(135deg, #f87171, #ef4444)" icon={<ErrorIcon />} onClick={() => navigate('/devices?status=Offline')} />
        <DeviceStatusCard loading={summaryLoading} label={t("dashboard.maintenance")} value={summary?.maintenanceDevices ?? 0} color={theme.palette.info.main} gradient="linear-gradient(135deg, #38bdf8, #0ea5e9)" icon={<BuildIcon />} onClick={() => navigate('/devices?status=Maintenance')} />
      </Box>

      <Box sx={{ display: 'grid', gap: 3, gridTemplateColumns: { xs: '1fr', lg: '2fr 1fr' }, mb: 4 }}>
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 3 }}>
          <motion.div variants={itemVariants}>
            <GlassCard>
              <CardContent sx={{ p: 0, '&:last-child': { pb: 0 } }}>
                <Box sx={{ p: 2, pb: 1, display: 'flex', alignItems: 'center', gap: 1.5 }}>
                  <MapIcon color="primary" /> 
                  <Typography variant="h6" sx={{ fontWeight: 700 }}>Radar Satelital</Typography>
                </Box>
                <Box sx={{ height: 300, width: '100%', bgcolor: '#0b0f19' }}>
                  {devicesLoading ? (
                    <Skeleton variant="rectangular" width="100%" height="100%" sx={{ bgcolor: 'rgba(255,255,255,0.05)' }} />
                  ) : (
                    <MapContainer center={[0, 0]} zoom={2} style={{ height: '100%', width: '100%', zIndex: 0 }} zoomControl={false}>
                      <TileLayer
                        url="https://{s}.basemaps.cartocdn.com/dark_all/{z}/{x}/{y}{r}.png"
                        attribution='&copy; <a href="https://carto.com/">CARTO</a>'
                      />
                      {devicesWithLoc.map((d: any) => (
                        <Marker key={d.id} position={[d.lat, d.lng]} icon={getCustomIcon(d.status)}>
                          <Popup>
                            <strong>{d.deviceName}</strong><br/>{d.status}
                          </Popup>
                        </Marker>
                      ))}
                    </MapContainer>
                  )}
                </Box>
              </CardContent>
            </GlassCard>
          </motion.div>

          <motion.div variants={itemVariants}>
            <GlassCard>
              <CardContent>
                <Typography variant="h6" sx={{ fontWeight: 700, mb: 3, display: 'flex', alignItems: 'center', gap: 1.5 }}>
                  <TrendingUpIcon color="primary" /> Network Activity Trend
                </Typography>
                <Box sx={{ height: 250, width: '100%' }}>
                  {summaryLoading ? <Skeleton variant="rectangular" width="100%" height="100%" /> : (
                    <ResponsiveContainer width="100%" height="100%">
                      <AreaChart data={summary?.totalDevices === 0 ? trendData.map(d => ({...d, activity: 0})) : trendData} margin={{ top: 10, right: 10, left: -20, bottom: 0 }}>
                        <defs>
                          <linearGradient id="colorActivity" x1="0" y1="0" x2="0" y2="1">
                            <stop offset="5%" stopColor={theme.palette.primary.main} stopOpacity={0.4}/>
                            <stop offset="95%" stopColor={theme.palette.primary.main} stopOpacity={0}/>
                          </linearGradient>
                        </defs>
                        <CartesianGrid strokeDasharray="3 3" vertical={false} stroke={alpha(theme.palette.divider, 0.4)} />
                        <XAxis dataKey="time" stroke={theme.palette.text.secondary} fontSize={12} tickLine={false} axisLine={false} />
                        <YAxis stroke={theme.palette.text.secondary} fontSize={12} tickLine={false} axisLine={false} />
                        <RechartsTooltip contentStyle={{ borderRadius: 8, border: 'none', boxShadow: '0 4px 12px rgba(0,0,0,0.1)', background: theme.palette.background.paper }} />
                        <Area type="monotone" dataKey="activity" stroke={theme.palette.primary.main} strokeWidth={3} fillOpacity={1} fill="url(#colorActivity)" />
                      </AreaChart>
                    </ResponsiveContainer>
                  )}
                </Box>
              </CardContent>
            </GlassCard>
          </motion.div>

          <motion.div variants={itemVariants}>
            <GlassCard>
              <CardContent>
                <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 3 }}>
                  <Typography variant="h6" sx={{ fontWeight: 700, display: 'flex', alignItems: 'center', gap: 1.5 }}>
                    <NotificationsActiveIcon color="warning" /> {t("dashboard.activeAlerts")}
                  </Typography>
                  {stats && (
                    <Chip label={`${stats.totalActive} ${t("dashboard.active")}`} color="error" variant="outlined" sx={{ fontWeight: 700 }} />
                  )}
                </Box>

                {alertsLoading ? (
                  <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
                    {[1,2,3].map(i => <Skeleton key={i} variant="rectangular" height={80} sx={{ borderRadius: 2 }} />)}
                  </Box>
                ) : !alerts || alerts.length === 0 ? (
                  <Box sx={{ textAlign: 'center', py: 6, opacity: 0.6 }}>
                    <CheckCircleIcon color="success" sx={{ fontSize: 48, mb: 2, opacity: 0.8 }} />
                    <Typography variant="h6" color="text.secondary">{t("dashboard.noActiveAlerts")}</Typography>
                    <Typography variant="body2" color="text.secondary">All systems are nominal</Typography>
                  </Box>
                ) : (
                  <List sx={{ maxHeight: 350, overflow: 'auto', p: 0 }}>
                    {alerts.slice(0, 20).map((alert: any, index: number) => (
                      <React.Fragment key={alert.id}>
                        <ListItem alignItems="flex-start" sx={{ px: 1, py: 2, borderRadius: 2, transition: 'background 0.2s', '&:hover': { bgcolor: alpha(theme.palette.action.hover, 0.1) } }}>
                          <ListItemText
                            primary={
                              <Box sx={{ display: 'flex', alignItems: 'center', gap: 1.5, mb: 1 }}>
                                <Chip size="small" label={alert.severity} color={getSeverityColor(alert.severity)} sx={{ fontWeight: 700, borderRadius: 1.5, height: 22 }} />
                                <Typography variant="subtitle1" sx={{ fontWeight: 700 }}>{alert.title}</Typography>
                              </Box>
                            }
                            secondary={
                              <>
                                <Typography component="span" variant="body2" color="text.primary" sx={{ display: 'block', mb: 1 }}>{alert.description}</Typography>
                                <Typography component="span" variant="caption" color="text.secondary" sx={{ fontWeight: 500, display: 'flex', alignItems: 'center', gap: 0.5 }}>
                                  <AccessTimeIcon sx={{ fontSize: 14 }} /> {new Date(alert.createdAt).toLocaleString()}
                                </Typography>
                              </>
                            }
                          />
                          <Box sx={{ display: 'flex', gap: 1, ml: 2, flexDirection: 'column' }}>
                            <Button size="small" variant="contained" color="primary" onClick={() => navigate(`/devices/${alert.deviceId}`)} sx={{ borderRadius: 2 }}>{t("dashboard.actions.device")}</Button>
                            {alert.status === 'Open' && (
                              <Button size="small" variant="outlined" color="warning" onClick={() => acknowledgeAlert.mutate(alert.id)} sx={{ borderRadius: 2 }}>{t("dashboard.actions.ack")}</Button>
                            )}
                          </Box>
                        </ListItem>
                        {index < alerts.length - 1 && <Divider component="li" sx={{ my: 0.5, opacity: 0.5 }} />}
                      </React.Fragment>
                    ))}
                  </List>
                )}
              </CardContent>
            </GlassCard>
          </motion.div>
        </Box>

        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 3 }}>
          <motion.div variants={itemVariants}>
            <GlassCard>
              <CardContent>
                <Typography variant="h6" sx={{ fontWeight: 700, mb: 2, display: 'flex', alignItems: 'center', gap: 1.5 }}>
                  <PieChartIcon color="primary" /> Device Distribution
                </Typography>
                <Box sx={{ height: 220, position: 'relative' }}>
                  {summaryLoading ? <Skeleton variant="circular" width={200} height={200} sx={{ mx: 'auto' }} /> : (
                    deviceData.every(d => d.value === 0) ? (
                      <Box sx={{ display: 'flex', height: '100%', alignItems: 'center', justifyContent: 'center' }}>
                        <Typography color="text.secondary">No Data Available</Typography>
                      </Box>
                    ) : (
                      <>
                        <ResponsiveContainer width="100%" height="100%">
                          <PieChart>
                            <Pie data={deviceData} innerRadius={60} outerRadius={80} paddingAngle={5} dataKey="value">
                              {deviceData.map((entry, index) => <Cell key={`cell-${index}`} fill={entry.color} />)}
                            </Pie>
                            <RechartsTooltip contentStyle={{ borderRadius: 8, border: 'none', boxShadow: '0 4px 12px rgba(0,0,0,0.1)' }} itemStyle={{ fontWeight: 600 }} />
                          </PieChart>
                        </ResponsiveContainer>
                        <Box sx={{ position: 'absolute', top: '50%', left: '50%', transform: 'translate(-50%, -50%)', textAlign: 'center' }}>
                          <Typography variant="h4" sx={{ fontWeight: 800 }}>{summary?.totalDevices ?? 0}</Typography>
                          <Typography variant="caption" color="text.secondary" sx={{ fontWeight: 600 }}>TOTAL</Typography>
                        </Box>
                      </>
                    )
                  )}
                </Box>
              </CardContent>
            </GlassCard>
          </motion.div>

          <motion.div variants={itemVariants}>
            <GlassCard>
              <CardContent>
                <Typography variant="h6" sx={{ fontWeight: 700, mb: 2, display: 'flex', alignItems: 'center', gap: 1.5 }}>
                  <SignalCellularAltIcon color="primary" /> {t("dashboard.signalQuality")}
                </Typography>
                {summaryLoading ? (
                  <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
                    {[1,2,3,4].map(i => <Skeleton key={i} variant="text" height={40} />)}
                  </Box>
                ) : (
                  summary?.latestTelemetry && summary.latestTelemetry.filter((t: any) => t.metricName === 'rssi').length > 0 ? (
                    <List sx={{ p: 0 }}>
                      {summary.latestTelemetry
                        .filter((t: any) => t.metricName === 'rssi')
                        .map((t: any, index: number, arr: any) => (
                          <React.Fragment key={`${t.deviceId}-${t.streamName}`}>
                            <ListItem sx={{ px: 0, py: 1.5, display: 'flex', justifyContent: 'space-between' }}>
                              <Button variant="text" size="small" onClick={() => navigate(`/devices/${t.deviceId}`)} sx={{ minWidth: 'auto', p: 0, textTransform: 'none', fontWeight: 600 }}>
                                {t.deviceId.substring(0, 8)}...
                              </Button>
                              <Box sx={{ width: '60%' }}><SignalBar rssi={t.latestValue} /></Box>
                            </ListItem>
                            {index < arr.length - 1 && <Divider component="li" sx={{ opacity: 0.5 }} />}
                          </React.Fragment>
                        ))}
                    </List>
                  ) : (
                    <Box sx={{ textAlign: 'center', py: 4, opacity: 0.6 }}>
                      <Typography color="text.secondary">{t("dashboard.noSignalData")}</Typography>
                    </Box>
                  )
                )}
              </CardContent>
            </GlassCard>
          </motion.div>
        </Box>
      </Box>
    </Box>
  );
}
