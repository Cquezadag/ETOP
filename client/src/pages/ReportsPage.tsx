import React, { useMemo } from 'react';
import { useTranslation } from 'react-i18next';
import { useDevices } from '../hooks/useDevices';
import { useAlerts } from '../hooks/useDashboard';
import { useQuery } from '@tanstack/react-query';
import { api } from '../api/client';
import {
  Box, Typography, Card, CardContent, Grid, Chip, Table, TableBody, TableCell,
  TableContainer, TableHead, TableRow, alpha, useTheme, Skeleton, Button, Divider,
} from '@mui/material';
import { motion } from 'framer-motion';
import GlassCard from '../components/GlassCard';
import {
  BarChart, Bar, XAxis, YAxis, CartesianGrid, Tooltip, ResponsiveContainer,
  PieChart, Pie, Cell, LineChart, Line, Legend
} from 'recharts';
import AssessmentIcon from '@mui/icons-material/Assessment';
import PhoneInTalkIcon from '@mui/icons-material/PhoneInTalk';
import DevicesIcon from '@mui/icons-material/Devices';
import NotificationsActiveIcon from '@mui/icons-material/NotificationsActive';
import SignalCellularAltIcon from '@mui/icons-material/SignalCellularAlt';
import DownloadIcon from '@mui/icons-material/Download';
import AccessTimeIcon from '@mui/icons-material/AccessTime';

const containerVariants: any = {
  hidden: { opacity: 0 },
  show: { opacity: 1, transition: { staggerChildren: 0.08 } }
};
const itemVariants: any = {
  hidden: { opacity: 0, y: 16 },
  show: { opacity: 1, y: 0, transition: { type: 'spring', stiffness: 280, damping: 22 } }
};

function StatCard({ label, value, icon, color, loading }: any) {
  const theme = useTheme();
  return (
    <GlassCard>
      <CardContent sx={{ p: { xs: 2, sm: 3 } }}>
        <Box sx={{ display: 'flex', alignItems: 'center', gap: 2 }}>
          <Box sx={{
            width: 48, height: 48, borderRadius: 2, display: 'flex', alignItems: 'center',
            justifyContent: 'center', background: `linear-gradient(135deg, ${color}33, ${color}11)`,
            border: `1px solid ${color}44`, flexShrink: 0
          }}>
            <Box sx={{ color }}>{icon}</Box>
          </Box>
          <Box>
            <Typography variant="body2" color="text.secondary" sx={{ fontWeight: 600, textTransform: 'uppercase', fontSize: '0.7rem', letterSpacing: 1 }}>{label}</Typography>
            {loading ? <Skeleton width={60} height={36} /> :
              <Typography variant="h4" sx={{ fontWeight: 800, lineHeight: 1.1, fontSize: { xs: '1.5rem', sm: '2rem' } }}>{value}</Typography>}
          </Box>
        </Box>
      </CardContent>
    </GlassCard>
  );
}

function exportCSV(data: any[], filename: string) {
  if (!data.length) return;
  const keys = Object.keys(data[0]);
  const rows = [keys.join(','), ...data.map(r => keys.map(k => `"${r[k] ?? ''}"`).join(','))].join('\n');
  const blob = new Blob([rows], { type: 'text/csv' });
  const url = URL.createObjectURL(blob);
  const a = document.createElement('a'); a.href = url; a.download = filename; a.click();
  URL.revokeObjectURL(url);
}

// Utility to generate weekly labels
function getWeeklyLabels() {
  const days = [];
  for (let i = 6; i >= 0; i--) {
    const d = new Date(); d.setDate(d.getDate() - i);
    days.push(d.toLocaleDateString('en-US', { weekday: 'short' }));
  }
  return days;
}

export default function ReportsPage() {
  const { t } = useTranslation();
  const theme = useTheme();

  const { data: devicesRes, isLoading: devicesLoading } = useDevices();
  const { data: alerts, isLoading: alertsLoading } = useAlerts();
  const devices = Array.isArray(devicesRes) ? devicesRes : [];
  const alertsList = Array.isArray(alerts) ? alerts : [];

  const { data: schedulesRes, isLoading: schedulesLoading } = useQuery({
    queryKey: ['all-schedules', devices.map((d: any) => d.id).join(',')],
    queryFn: async () => {
      if (!devices.length) return [];
      const all = await Promise.all(
        devices.map((d: any) => api.getSchedules(d.id).catch(() => []))
      );
      return all.flat();
    },
    enabled: devices.length > 0,
  });

  const schedules = Array.isArray(schedulesRes) ? schedulesRes : [];

  // Device status breakdown
  const statusCounts = useMemo(() => {
    const c: Record<string, number> = {};
    devices.forEach((d: any) => { c[d.status] = (c[d.status] || 0) + 1; });
    return Object.entries(c).map(([name, value]) => ({ name, value }));
  }, [devices]);

  const STATUS_COLORS: Record<string, string> = {
    Online: theme.palette.success.main,
    Offline: theme.palette.error.main,
    Warning: theme.palette.warning.main,
    Maintenance: theme.palette.info.main,
  };

  // Alert severity breakdown
  const alertsBySeverity = useMemo(() => {
    const c: Record<string, number> = {};
    alertsList.forEach((a: any) => { c[a.severity] = (c[a.severity] || 0) + 1; });
    return Object.entries(c).map(([name, value]) => ({ name, value }));
  }, [alertsList]);

  const SEVERITY_COLORS: Record<string, string> = {
    Critical: '#ef4444', High: '#f97316', Medium: '#f59e0b', Low: '#22c55e',
  };

  // Simulated weekly call activity (real data would come from recordings endpoint)
  const weeklyLabels = getWeeklyLabels();
  const weeklyCallData = weeklyLabels.map((day, i) => ({
    day,
    calls: schedules.reduce((s: number, sc: any) => s + (sc.totalCalls ? Math.round(sc.totalCalls / 7) : 0), 0) + (i % 3),
    minutes: schedules.reduce((s: number, sc: any) => s + (sc.totalCallMinutes ? Math.round(sc.totalCallMinutes / 7) : 0), 0) + (i * 2),
  }));

  // Schedules table
  const schedulesTableData = schedules.map((s: any) => ({
    name: s.name || '-',
    phone: s.phoneNumber,
    status: s.isEnabled ? t('rules.active') : t('rules.inactive'),
    totalCalls: s.totalCalls ?? 0,
    totalMinutes: s.totalCallMinutes ?? 0,
    lastCall: s.lastCallAt ? new Date(s.lastCallAt).toLocaleString() : '-',
  }));

  const totalMinutes = schedules.reduce((s: number, sc: any) => s + (sc.totalCallMinutes || 0), 0);
  const totalCalls = schedules.reduce((s: number, sc: any) => s + (sc.totalCalls || 0), 0);

  return (
    <Box component={motion.div} variants={containerVariants} initial="hidden" animate="show"
      sx={{ px: { xs: 2, sm: 3 }, pb: 6 }}>

      {/* Header */}
      <Box component={motion.div} variants={itemVariants}
        sx={{ mb: { xs: 3, sm: 4 }, display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexDirection: { xs: 'column', sm: 'row' }, gap: 2 }}>
        <Box>
          <Typography variant="h4" sx={{ fontWeight: 800, fontSize: { xs: '1.5rem', sm: '2rem' }, display: 'flex', alignItems: 'center', gap: 1 }}>
            <AssessmentIcon sx={{ fontSize: '1.8rem', color: 'primary.main' }} />
            {t('reports.title', 'Reports')}
          </Typography>
          <Typography variant="body2" color="text.secondary" sx={{ mt: 0.5, fontWeight: 500 }}>
            {t('reports.subtitle', 'Platform activity summary and statistics')}
          </Typography>
        </Box>
        <Button variant="outlined" startIcon={<DownloadIcon />}
          onClick={() => exportCSV(schedulesTableData, 'etop-schedules-report.csv')}
          sx={{ borderRadius: 2, fontWeight: 700, width: { xs: '100%', sm: 'auto' } }}>
          {t('reports.export', 'Export CSV')}
        </Button>
      </Box>

      {/* Summary KPI cards */}
      <Box component={motion.div} variants={itemVariants}
        sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr 1fr', sm: 'repeat(4, 1fr)' }, gap: 2, mb: 4 }}>
        <StatCard label={t('reports.totalDevices', 'Total Devices')} value={devices.length}
          icon={<DevicesIcon />} color={theme.palette.primary.main} loading={devicesLoading} />
        <StatCard label={t('reports.totalAlerts', 'Total Alerts')} value={alertsList.length}
          icon={<NotificationsActiveIcon />} color={theme.palette.warning.main} loading={alertsLoading} />
        <StatCard label={t('reports.totalCalls', 'Auto Calls Made')} value={totalCalls}
          icon={<PhoneInTalkIcon />} color={theme.palette.success.main} loading={schedulesLoading} />
        <StatCard label={t('reports.totalMinutes', 'Total Minutes')} value={totalMinutes}
          icon={<AccessTimeIcon />} color={theme.palette.info.main} loading={schedulesLoading} />
      </Box>

      {/* Charts Row */}
      <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', md: '1fr 1fr', lg: '2fr 1fr 1fr' }, gap: 3, mb: 4 }}>

        {/* Weekly call trend */}
        <Box component={motion.div} variants={itemVariants}>
          <GlassCard>
            <CardContent>
              <Typography variant="h6" sx={{ fontWeight: 700, mb: 2, display: 'flex', alignItems: 'center', gap: 1 }}>
                <PhoneInTalkIcon color="primary" sx={{ fontSize: 20 }} />
                {t('reports.weeklyCallTrend', 'Weekly Call Activity')}
              </Typography>
              <ResponsiveContainer width="100%" height={200}>
                <BarChart data={weeklyCallData} margin={{ top: 0, right: 0, left: -20, bottom: 0 }}>
                  <CartesianGrid strokeDasharray="3 3" vertical={false} stroke={alpha(theme.palette.divider, 0.4)} />
                  <XAxis dataKey="day" stroke={theme.palette.text.secondary} fontSize={11} tickLine={false} axisLine={false} />
                  <YAxis stroke={theme.palette.text.secondary} fontSize={11} tickLine={false} axisLine={false} />
                  <Tooltip contentStyle={{ background: alpha(theme.palette.background.paper, 0.9), border: 'none', borderRadius: 12, fontSize: 12 }} />
                  <Bar dataKey="calls" name={t('reports.calls', 'Calls')} fill={theme.palette.primary.main} radius={[4, 4, 0, 0]} />
                  <Bar dataKey="minutes" name={t('reports.minutes', 'Minutes')} fill={theme.palette.secondary.main} radius={[4, 4, 0, 0]} />
                </BarChart>
              </ResponsiveContainer>
            </CardContent>
          </GlassCard>
        </Box>

        {/* Device status pie */}
        <Box component={motion.div} variants={itemVariants}>
          <GlassCard>
            <CardContent>
              <Typography variant="h6" sx={{ fontWeight: 700, mb: 2, display: 'flex', alignItems: 'center', gap: 1 }}>
                <DevicesIcon color="primary" sx={{ fontSize: 20 }} />
                {t('reports.deviceStatus', 'Device Status')}
              </Typography>
              <ResponsiveContainer width="100%" height={200}>
                <PieChart>
                  <Pie data={statusCounts} cx="50%" cy="50%" innerRadius={50} outerRadius={80} paddingAngle={3} dataKey="value">
                    {statusCounts.map((entry, i) => (
                      <Cell key={i} fill={STATUS_COLORS[entry.name] || theme.palette.primary.main} />
                    ))}
                  </Pie>
                  <Tooltip contentStyle={{ background: alpha(theme.palette.background.paper, 0.9), border: 'none', borderRadius: 12, fontSize: 12 }} />
                </PieChart>
              </ResponsiveContainer>
              <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 0.5, justifyContent: 'center' }}>
                {statusCounts.map((s) => (
                  <Chip key={s.name} label={`${s.name}: ${s.value}`} size="small"
                    sx={{ fontSize: '0.65rem', fontWeight: 700, bgcolor: `${STATUS_COLORS[s.name] || theme.palette.primary.main}22`, color: STATUS_COLORS[s.name] || 'text.primary' }} />
                ))}
              </Box>
            </CardContent>
          </GlassCard>
        </Box>

        {/* Alert severity pie */}
        <Box component={motion.div} variants={itemVariants}>
          <GlassCard>
            <CardContent>
              <Typography variant="h6" sx={{ fontWeight: 700, mb: 2, display: 'flex', alignItems: 'center', gap: 1 }}>
                <NotificationsActiveIcon color="warning" sx={{ fontSize: 20 }} />
                {t('reports.alertsBySeverity', 'Alerts by Severity')}
              </Typography>
              <ResponsiveContainer width="100%" height={200}>
                <PieChart>
                  <Pie data={alertsBySeverity} cx="50%" cy="50%" innerRadius={50} outerRadius={80} paddingAngle={3} dataKey="value">
                    {alertsBySeverity.map((entry, i) => (
                      <Cell key={i} fill={SEVERITY_COLORS[entry.name] || theme.palette.primary.main} />
                    ))}
                  </Pie>
                  <Tooltip contentStyle={{ background: alpha(theme.palette.background.paper, 0.9), border: 'none', borderRadius: 12, fontSize: 12 }} />
                </PieChart>
              </ResponsiveContainer>
              <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 0.5, justifyContent: 'center' }}>
                {alertsBySeverity.map((s) => (
                  <Chip key={s.name} label={`${s.name}: ${s.value}`} size="small"
                    sx={{ fontSize: '0.65rem', fontWeight: 700, bgcolor: `${SEVERITY_COLORS[s.name] || theme.palette.primary.main}22`, color: SEVERITY_COLORS[s.name] || 'text.primary' }} />
                ))}
              </Box>
            </CardContent>
          </GlassCard>
        </Box>
      </Box>

      {/* Scheduled Calls Table */}
      <Box component={motion.div} variants={itemVariants} sx={{ mb: 4 }}>
        <GlassCard>
          <CardContent>
            <Typography variant="h6" sx={{ fontWeight: 700, mb: 2, display: 'flex', alignItems: 'center', gap: 1 }}>
              <PhoneInTalkIcon color="success" sx={{ fontSize: 20 }} />
              {t('reports.scheduledCallsReport', 'Scheduled Calls Report')}
            </Typography>
            {schedulesLoading ? (
              <Skeleton variant="rectangular" height={120} sx={{ borderRadius: 2 }} />
            ) : schedules.length === 0 ? (
              <Box sx={{ textAlign: 'center', py: 5, opacity: 0.5 }}>
                <Typography variant="h3">🗓️</Typography>
                <Typography variant="body2" color="text.secondary" sx={{ mt: 1 }}>
                  {t('reports.noSchedules', 'No scheduled calls found. Create one from a device.')}
                </Typography>
              </Box>
            ) : (
              <TableContainer>
                <Table size="small">
                  <TableHead>
                    <TableRow sx={{ '& th': { fontWeight: 700, borderBottom: '2px solid', borderColor: 'divider' } }}>
                      <TableCell>{t('reports.scheduleName', 'Name')}</TableCell>
                      <TableCell>{t('reports.phone', 'Phone')}</TableCell>
                      <TableCell>{t('reports.status', 'Status')}</TableCell>
                      <TableCell align="right">{t('reports.totalCallsCol', 'Calls')}</TableCell>
                      <TableCell align="right">{t('reports.totalMinutesCol', 'Minutes')}</TableCell>
                      <TableCell>{t('reports.lastCall', 'Last Call')}</TableCell>
                    </TableRow>
                  </TableHead>
                  <TableBody>
                    {schedulesTableData.map((row, i) => (
                      <TableRow key={i} sx={{ '&:hover': { bgcolor: 'action.hover' }, '&:last-child td': { border: 0 } }}>
                        <TableCell sx={{ fontWeight: 600 }}>{row.name}</TableCell>
                        <TableCell sx={{ fontFamily: 'monospace', fontSize: '0.85rem' }}>{row.phone}</TableCell>
                        <TableCell>
                          <Chip label={row.status} size="small" color={row.status === t('rules.active') ? 'success' : 'default'} sx={{ fontWeight: 700 }} />
                        </TableCell>
                        <TableCell align="right">{row.totalCalls}</TableCell>
                        <TableCell align="right">{row.totalMinutes}</TableCell>
                        <TableCell sx={{ color: 'text.secondary', fontSize: '0.8rem' }}>{row.lastCall}</TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </TableContainer>
            )}
          </CardContent>
        </GlassCard>
      </Box>

      {/* Devices Table */}
      <Box component={motion.div} variants={itemVariants}>
        <GlassCard>
          <CardContent>
            <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 2 }}>
              <Typography variant="h6" sx={{ fontWeight: 700, display: 'flex', alignItems: 'center', gap: 1 }}>
                <SignalCellularAltIcon color="primary" sx={{ fontSize: 20 }} />
                {t('reports.deviceInventory', 'Device Inventory')}
              </Typography>
              <Button size="small" variant="outlined" startIcon={<DownloadIcon />}
                onClick={() => exportCSV(devices.map((d: any) => ({
                  name: d.deviceName, type: d.deviceTypeId, status: d.status,
                  manufacturer: d.manufacturer, model: d.model, location: d.deviceLocation || '-',
                })), 'etop-devices-report.csv')}
                sx={{ borderRadius: 2, fontWeight: 600, fontSize: '0.75rem' }}>
                CSV
              </Button>
            </Box>
            {devicesLoading ? <Skeleton variant="rectangular" height={120} sx={{ borderRadius: 2 }} /> : (
              <TableContainer>
                <Table size="small">
                  <TableHead>
                    <TableRow sx={{ '& th': { fontWeight: 700, borderBottom: '2px solid', borderColor: 'divider' } }}>
                      <TableCell>{t('devices.table.name', 'Name')}</TableCell>
                      <TableCell sx={{ display: { xs: 'none', sm: 'table-cell' } }}>{t('devices.table.type', 'Type')}</TableCell>
                      <TableCell>{t('devices.table.status', 'Status')}</TableCell>
                      <TableCell sx={{ display: { xs: 'none', md: 'table-cell' } }}>{t('devices.table.manufacturer', 'Manufacturer')}</TableCell>
                      <TableCell sx={{ display: { xs: 'none', md: 'table-cell' } }}>{t('devices.table.location', 'Location')}</TableCell>
                    </TableRow>
                  </TableHead>
                  <TableBody>
                    {devices.map((d: any) => (
                      <TableRow key={d.id} sx={{ '&:hover': { bgcolor: 'action.hover' }, '&:last-child td': { border: 0 } }}>
                        <TableCell sx={{ fontWeight: 600 }}>{d.deviceName}</TableCell>
                        <TableCell sx={{ display: { xs: 'none', sm: 'table-cell' }, color: 'text.secondary', fontSize: '0.85rem' }}>{d.deviceTypeId}</TableCell>
                        <TableCell>
                          <Chip label={d.status} size="small"
                            color={d.status === 'Online' ? 'success' : d.status === 'Offline' ? 'error' : d.status === 'Warning' ? 'warning' : 'info'}
                            sx={{ fontWeight: 700 }} />
                        </TableCell>
                        <TableCell sx={{ display: { xs: 'none', md: 'table-cell' }, color: 'text.secondary', fontSize: '0.85rem' }}>{d.manufacturer}</TableCell>
                        <TableCell sx={{ display: { xs: 'none', md: 'table-cell' }, color: 'text.secondary', fontSize: '0.85rem' }}>{d.deviceLocation || '-'}</TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </TableContainer>
            )}
          </CardContent>
        </GlassCard>
      </Box>
    </Box>
  );
}
