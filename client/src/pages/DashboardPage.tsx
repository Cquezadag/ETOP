import React from 'react';
import { useNavigate } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { useAuth } from '../auth/AuthContext';
import { useDashboardSummary, useAlerts, useAlertStats, useAcknowledgeAlert, useHourlyActivity } from '../hooks/useDashboard';
import { useDevices, useGlobalActiveCall } from '../hooks/useDevices';
import { PieChart, Pie, Cell, ResponsiveContainer, Tooltip as RechartsTooltip, AreaChart, Area, XAxis, YAxis, CartesianGrid } from 'recharts';
import RadarMap from '../components/RadarMap';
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
    <Box onClick={onClick} sx={{ 
      p: { xs: '6px 4px', sm: 1.5 }, 
      border: '1px solid', 
      borderColor: `${color}30`,
      borderRadius: 2,
      background: `linear-gradient(135deg, ${color}08 0%, ${color}03 100%)`,
      cursor: 'pointer',
      textAlign: 'center',
      transition: 'all 0.2s ease',
      '&:hover': { borderColor: `${color}60`, transform: 'translateY(-1px)' }
    }}>
      <Box sx={{ color, mb: 0.5, display: 'flex', justifyContent: 'center', transform: { xs: 'scale(0.7)', sm: 'scale(0.9)' } }}>{icon}</Box>
      {loading ? (
        <Skeleton variant="text" width={40} height={24} />
      ) : (
        <Typography sx={{ fontWeight: 800, color: 'text.primary', lineHeight: 1, fontSize: { xs: '1rem', sm: '1.5rem' } }}>{value}</Typography>
      )}
      <Typography sx={{ fontWeight: 600, color: 'text.secondary', fontSize: { xs: '0.45rem', sm: '0.6rem' }, textTransform: 'uppercase', letterSpacing: 0.3, lineHeight: 1.2, mt: 0.3 }}>{label}</Typography>
    </Box>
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
  const now = new Date();
  for (let i = 23; i >= 0; i--) {
    const d = new Date();
    d.setHours(d.getHours() - i);
    val = Math.max(10, Math.min(100, val + (Math.random() * 40 - 20)));
    data.push({ time: `${d.getHours().toString().padStart(2, '0')}:00`, activity: Math.round(val) });
  }
  return data;
};
const fallbackTrendData = generateTrendData();

export default function DashboardPage() {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const theme = useTheme();
  const { user } = useAuth();
  
  const { data: activeCall } = useGlobalActiveCall();
  const isInCall = !!activeCall?.isActive;
  const summaryRefetchMs = isInCall ? 3000 : 10000;
  const { data: summary, isLoading: summaryLoading } = useDashboardSummary(summaryRefetchMs);
  const { data: alerts, isLoading: alertsLoading } = useAlerts();
  const { data: stats } = useAlertStats();
  const { data: devicesRes, isLoading: devicesLoading } = useDevices();
  const { data: hourlyActivity } = useHourlyActivity();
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

  // Extract RSSI/BER from latest telemetry for map tooltip
  const latestRssi = summary?.latestTelemetry?.find((t: any) => t.metricName === 'rssi');
  const latestBer = summary?.latestTelemetry?.find((t: any) => t.metricName === 'ber');
  const deviceTelemetry = (latestRssi || latestBer) ? { rssi: latestRssi?.latestValue, ber: latestBer?.latestValue } : undefined;

  const devicesWithLoc = Array.isArray(devicesRes) ? devicesRes.map((d: any) => {
    try {
      if (d.location?.latitude !== undefined && d.location?.longitude !== undefined) {
        return { ...d, lat: d.location.latitude, lng: d.location.longitude };
      }
      if (d.deviceLocation && d.deviceLocation.includes(',')) {
        const parts = d.deviceLocation.replace(/[Lat:Lng ]/g, '').split(',');
        const lat = parseFloat(parts[0]);
        const lng = parseFloat(parts[1]);
        if (!isNaN(lat) && !isNaN(lng)) return { ...d, lat, lng };
      }
    } catch {}
    return { ...d, lat: 0, lng: 0 };
  }) : [];

  // Smart map center: average of valid device positions, fallback to world view
  const validDevices = devicesWithLoc.filter((d: any) => d.lat !== 0 || d.lng !== 0);
  const mapCenter: [number, number] = validDevices.length > 0
    ? [validDevices.reduce((s: number, d: any) => s + d.lat, 0) / validDevices.length,
       validDevices.reduce((s: number, d: any) => s + d.lng, 0) / validDevices.length]
    : [0, 0];
  const mapZoom = validDevices.length === 1 ? 10 : validDevices.length > 1 ? 4 : 2;

  return (
    <Box sx={{ pb: 4 }} component={motion.div} variants={containerVariants} initial="hidden" animate="show">
      <Snackbar open={welcomeOpen} anchorOrigin={{ vertical: 'top', horizontal: 'center' }} sx={{ mt: { xs: 6, sm: 8 } }}>
        <Alert severity="success" variant="filled" sx={{ borderRadius: 3, fontWeight: 600, boxShadow: '0 8px 32px rgba(0,0,0,0.2)' }}>
          {t('dashboard.welcomeMsg', `Ingreso validado. ¡Bienvenido, ${user?.displayName || 'Admin'}!`)}
        </Alert>
      </Snackbar>

      <Box component={motion.div} variants={itemVariants} sx={{ display: 'grid', gap: { xs: 0.5, sm: 3 }, gridTemplateColumns: { xs: 'repeat(3, 1fr)', sm: 'repeat(5, 1fr)' }, mb: { xs: 1.5, sm: 5 }, mt: { xs: 1, sm: 0 } }}>
        <DeviceStatusCard loading={summaryLoading} label={t("dashboard.totalDevices")} value={summary?.totalDevices ?? 0} color={theme.palette.primary.main} gradient="linear-gradient(135deg, #60a5fa, #a78bfa)" icon={<RouterIcon />} onClick={() => navigate('/devices')} />
        <DeviceStatusCard loading={summaryLoading} label={t("dashboard.online")} value={summary?.onlineDevices ?? 0} color={theme.palette.success.main} gradient="linear-gradient(135deg, #34d399, #10b981)" icon={<CheckCircleIcon />} onClick={() => navigate('/devices?status=Online')} />
        <DeviceStatusCard loading={summaryLoading} label={t("dashboard.warning")} value={summary?.warningDevices ?? 0} color={theme.palette.warning.main} gradient="linear-gradient(135deg, #fbbf24, #f59e0b)" icon={<WarningIcon />} onClick={() => navigate('/devices?status=Degraded')} />
        <DeviceStatusCard loading={summaryLoading} label={t("dashboard.offline")} value={summary?.offlineDevices ?? 0} color={theme.palette.error.main} gradient="linear-gradient(135deg, #f87171, #ef4444)" icon={<ErrorIcon />} onClick={() => navigate('/devices?status=Offline')} />
        <DeviceStatusCard loading={summaryLoading} label={t("dashboard.maintenance")} value={summary?.maintenanceDevices ?? 0} color={theme.palette.info.main} gradient="linear-gradient(135deg, #38bdf8, #0ea5e9)" icon={<BuildIcon />} onClick={() => navigate('/devices?status=Maintenance')} />
      </Box>

      <Box sx={{ display: 'grid', gap: { xs: 1.5, sm: 3 }, gridTemplateColumns: { xs: '1fr', lg: '2fr 1fr' }, mb: { xs: 2, sm: 4 } }}>
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: { xs: 1.5, sm: 3 } }}>
          <motion.div variants={itemVariants}>
            <GlassCard>
              <CardContent sx={{ p: 0, '&:last-child': { pb: 0 } }}>
                <Box sx={{ p: { xs: 1, sm: 2 }, pb: 0.5, display: 'flex', alignItems: 'center', gap: 1 }}>
                  <MapIcon color="primary" sx={{ fontSize: { xs: 18, sm: 24 } }} /> 
                  <Typography variant="h6" sx={{ fontWeight: 700, fontSize: { xs: '0.85rem', sm: '1.1rem' } }}>{t('dashboard.satelliteRadar')}</Typography>
                </Box>
                <Box sx={{ height: { xs: 200, sm: 300 }, width: '100%', bgcolor: '#0b0f19', borderRadius: '0 0 12px 12px', overflow: 'hidden' }}>
                  {devicesLoading ? (
                    <Skeleton variant="rectangular" width="100%" height="100%" sx={{ bgcolor: 'rgba(255,255,255,0.05)' }} />
                  ) : (
                    <RadarMap devices={devicesWithLoc} activeCall={activeCall} height="100%" center={mapCenter} zoom={mapZoom} deviceTelemetry={deviceTelemetry} />
                  )}
                </Box>
              </CardContent>
            </GlassCard>
          </motion.div>

          <motion.div variants={itemVariants}>
            <GlassCard>
              <CardContent>
                <Typography variant="h6" sx={{ fontWeight: 700, mb: { xs: 1, sm: 3 }, display: 'flex', alignItems: 'center', gap: 1, fontSize: { xs: '0.85rem', sm: '1.1rem' } }}>
                  <TrendingUpIcon color="primary" sx={{ fontSize: { xs: 18, sm: 24 } }} /> {t('dashboard.networkActivity')}
                </Typography>
                <Box sx={{ height: { xs: 150, sm: 250 }, width: '100%' }}>
                  {summaryLoading ? <Skeleton variant="rectangular" width="100%" height="100%" /> : (
                    <ResponsiveContainer width="100%" height="100%">
                      <AreaChart data={hourlyActivity && hourlyActivity.length > 0 ? hourlyActivity.map((h: any) => { const hour = h.Hour || h.hour; if (!hour) return null; const [hh] = hour.split(':'); const localHour = new Date(); localHour.setUTCHours(parseInt(hh) || 0, 0, 0, 0); return { time: localHour.getHours().toString().padStart(2, '0') + ':00', activity: h.Count || h.count || 0 }; }).filter(Boolean) : fallbackTrendData} margin={{ top: 10, right: 10, left: -20, bottom: 0 }}>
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
                <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: { xs: 1, sm: 3 } }}>
                  <Typography variant="h6" sx={{ fontWeight: 700, display: 'flex', alignItems: 'center', gap: 1, fontSize: { xs: '0.85rem', sm: '1.1rem' } }}>
                    <TrendingUpIcon color="primary" sx={{ fontSize: { xs: 18, sm: 24 } }} /> {t('dashboard.networkActivity')}
                  </Typography>
                  {(!hourlyActivity || hourlyActivity.length === 0) && (
                    <Typography variant="caption" color="text.secondary" sx={{ fontStyle: 'italic' }}>Demo Data</Typography>
                  )}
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

        <Box sx={{ display: 'flex', flexDirection: 'column', gap: { xs: 1.5, sm: 3 } }}>
          <motion.div variants={itemVariants}>
            <GlassCard>
              <CardContent>
                <Typography variant="h6" sx={{ fontWeight: 700, mb: { xs: 1, sm: 2 }, display: 'flex', alignItems: 'center', gap: 1, fontSize: { xs: '0.85rem', sm: '1.1rem' } }}>
                  <PieChartIcon color="primary" sx={{ fontSize: { xs: 18, sm: 24 } }} /> {t('dashboard.deviceDistribution')}
                </Typography>
                <Box sx={{ height: { xs: 150, sm: 220 }, position: 'relative' }}>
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
                <Typography variant="h6" sx={{ fontWeight: 700, mb: { xs: 1, sm: 2 }, display: 'flex', alignItems: 'center', gap: 1, fontSize: { xs: '0.85rem', sm: '1.1rem' } }}>
                  <SignalCellularAltIcon color="primary" sx={{ fontSize: { xs: 18, sm: 24 } }} /> {t("dashboard.signalQuality")}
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
                        .map((t: any, index: number, arr: any) => {
                          const device = Array.isArray(devicesRes) ? devicesRes.find((d: any) => d.id === t.deviceId) : null;
                          return (
                          <React.Fragment key={`${t.deviceId}-${t.streamName}`}>
                            <ListItem sx={{ px: 0, py: 1.5, display: 'flex', justifyContent: 'space-between' }}>
                              <Button variant="text" size="small" onClick={() => navigate(`/devices/${t.deviceId}`)} sx={{ minWidth: 'auto', p: 0, textTransform: 'none', fontWeight: 600 }}>
                                {device?.deviceName || t.deviceId.substring(0, 8) + '...'}
                              </Button>
                              <Box sx={{ width: '60%' }}><SignalBar rssi={t.latestValue} /></Box>
                            </ListItem>
                            {index < arr.length - 1 && <Divider component="li" sx={{ opacity: 0.5 }} />}
                          </React.Fragment>
                          );
                        })}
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
