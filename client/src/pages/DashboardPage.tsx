import React from 'react';
import { useNavigate } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { useDashboardSummary, useAlerts, useAlertStats, useAcknowledgeAlert, useResolveAlert } from '../hooks/useDashboard';
import {
  Grid,
  Card,
  CardContent,
  Typography,
  Box,
  CircularProgress,
  List,
  ListItem,
  ListItemText,
  Button,
  Chip,
  LinearProgress,
  Divider,
} from '@mui/material';

function DeviceStatusCard({ label, value, color, icon }: { label: string; value: number; color: "primary"|"secondary"|"success"|"error"|"warning"|"info"; icon: string }) {
  return (
    <Card elevation={2} sx={{ height: '100%' }}>
      <CardContent>
        <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, mb: 1 }}>
          <Typography variant="h6">{icon}</Typography>
          <Typography variant="body2" color="text.secondary" sx={{ fontWeight: 600, textTransform: 'uppercase' }}>
            {label}
          </Typography>
        </Box>
        <Typography variant="h3" color={`${color}.main`} sx={{ fontWeight: 700 }}>
          {value}
        </Typography>
      </CardContent>
    </Card>
  );
}

function AlertStatsCard({ label, value, color }: { label: string; value: number; color: "primary"|"secondary"|"success"|"error"|"warning"|"info" }) {
  return (
    <Box sx={{ flex: 1, textAlign: 'center', p: 1.5, bgcolor: 'background.default', borderRadius: 2, border: 1, borderColor: 'divider' }}>
      <Typography variant="h5" color={`${color}.main`} sx={{ fontWeight: 700 }}>{value}</Typography>
      <Typography variant="caption" color="text.secondary" sx={{ fontWeight: 600, textTransform: 'uppercase' }}>{label}</Typography>
    </Box>
  );
}

function SignalBar({ rssi }: { rssi: number }) {
  const { t } = useTranslation();
  const level = rssi >= 20 ? t('dashboard.levels.excellent') : rssi >= 15 ? t('dashboard.levels.good') : rssi >= 10 ? t('dashboard.levels.fair') : rssi >= 5 ? t('dashboard.levels.poor') : t('dashboard.levels.noSignal');
  const color = rssi >= 15 ? 'success' : rssi >= 5 ? 'warning' : 'error';
  const progressValue = Math.min(100, Math.max(0, (rssi / 30) * 100)); // Normalize up to 30dBm

  return (
    <Box sx={{ width: '100%', minWidth: 120 }}>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', mb: 0.5 }}>
        <Typography variant="caption" color="text.secondary" sx={{ fontWeight: 600 }}>{rssi} dBm</Typography>
        <Typography variant="caption" color={`${color}.main`} sx={{ fontWeight: 600 }}>{level}</Typography>
      </Box>
      <LinearProgress variant="determinate" value={progressValue} color={color} sx={{ height: 6, borderRadius: 3 }} />
    </Box>
  );
}

function getSeverityColor(severity: string): "default" | "primary" | "secondary" | "error" | "info" | "success" | "warning" {
  switch (severity) {
    case 'Critical': return 'error';
    case 'High': return 'warning';
    case 'Medium': return 'warning';
    case 'Low': return 'success';
    default: return 'default';
  }
}

export default function DashboardPage() {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const { data: summary, isLoading: summaryLoading } = useDashboardSummary();
  const { data: alerts, isLoading: alertsLoading } = useAlerts();
  const { data: stats } = useAlertStats();
  const acknowledgeAlert = useAcknowledgeAlert();
  const resolveAlert = useResolveAlert();

  if (summaryLoading) return <Box sx={{ display: 'flex', justifyContent: 'center', p: 4 }}><CircularProgress /></Box>;

  return (
    <Box>
      <Typography variant="h4" sx={{ fontWeight: 700, mb: 3 }}>{t('dashboard.title')}</Typography>

      <Box sx={{ display: 'grid', gap: 2, gridTemplateColumns: { xs: '1fr', sm: '1fr 1fr', md: 'repeat(5, 1fr)' }, mb: 4 }}>
        <Box>
          <DeviceStatusCard label={t("dashboard.totalDevices")} value={summary?.totalDevices ?? 0} color="primary" icon="📡" />
        </Box>
        <Box>
          <DeviceStatusCard label={t("dashboard.online")} value={summary?.onlineDevices ?? 0} color="success" icon="🟢" />
        </Box>
        <Box>
          <DeviceStatusCard label={t("dashboard.warning")} value={summary?.warningDevices ?? 0} color="warning" icon="🟡" />
        </Box>
        <Box>
          <DeviceStatusCard label={t("dashboard.offline")} value={summary?.offlineDevices ?? 0} color="error" icon="🔴" />
        </Box>
        <Box>
          <DeviceStatusCard label={t("dashboard.maintenance")} value={summary?.maintenanceDevices ?? 0} color="info" icon="🔧" />
        </Box>
      </Box>

      <Box sx={{ display: 'grid', gap: 3, gridTemplateColumns: { xs: '1fr', md: '2fr 1fr' }, mb: 4 }}>
        <Box>
          <Card elevation={2} sx={{ height: '100%' }}>
            <CardContent>
              <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 2 }}>
                <Typography variant="h6" sx={{ fontWeight: 600 }}>{t("dashboard.activeAlerts")}</Typography>
                {stats && (
                  <Typography variant="body2" color="text.secondary" sx={{ fontWeight: 500 }}>
                    {stats.totalActive} {t("dashboard.active")}
                  </Typography>
                )}
              </Box>

              {/* Alert Stats Bar */}
              {stats && stats.totalActive > 0 && (
                <Box sx={{ display: 'flex', gap: 1, mb: 3 }}>
                  <AlertStatsCard label={t("dashboard.levels.critical")} value={stats.criticalCount} color="error" />
                  <AlertStatsCard label={t("dashboard.levels.high")} value={stats.highCount} color="warning" />
                  <AlertStatsCard label={t("dashboard.levels.medium")} value={stats.mediumCount} color="warning" />
                  <AlertStatsCard label={t("dashboard.levels.low")} value={stats.lowCount} color="success" />
                </Box>
              )}

              {alertsLoading ? (
                <Box sx={{ display: 'flex', justifyContent: 'center', p: 4 }}><CircularProgress size={32} /></Box>
              ) : !alerts || alerts.length === 0 ? (
                <Typography color="text.secondary" align="center" sx={{ py: 4 }}>{t("dashboard.noActiveAlerts")}</Typography>
              ) : (
                <List sx={{ maxHeight: 400, overflow: 'auto', p: 0 }}>
                  {alerts.slice(0, 20).map((alert, index) => (
                    <React.Fragment key={alert.id}>
                      <ListItem alignItems="flex-start" sx={{ px: 0, py: 1.5 }}>
                        <ListItemText
                          primary={
                            <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, mb: 0.5 }}>
                              <Chip size="small" label={alert.severity} color={getSeverityColor(alert.severity)} sx={{ fontWeight: 600, height: 20, fontSize: '0.7rem' }} />
                              <Typography variant="subtitle2" sx={{ fontWeight: 600 }}>{alert.title}</Typography>
                            </Box>
                          }
                          secondary={
                            <>
                              <Typography component="span" variant="body2" color="text.primary" sx={{ display: 'block' }}>
                                {alert.description}
                              </Typography>
                              <Typography component="span" variant="caption" color="text.secondary">
                                {new Date(alert.createdAt).toLocaleString()}
                              </Typography>
                            </>
                          }
                        />
                        <Box sx={{ display: 'flex', gap: 1, ml: 2 }}>
                          <Button size="small" variant="outlined" onClick={() => navigate(`/devices/${alert.deviceId}`)}>{t("dashboard.actions.device")}</Button>
                          {alert.status === 'Open' && (
                            <Button size="small" variant="outlined" color="warning" onClick={() => acknowledgeAlert.mutate(alert.id)}>{t("dashboard.actions.ack")}</Button>
                          )}
                          <Button size="small" variant="outlined" color="success" onClick={() => resolveAlert.mutate({ id: alert.id, resolution: 'Resolved from NOC' })}>{t("dashboard.actions.resolve")}</Button>
                        </Box>
                      </ListItem>
                      {index < alerts.length - 1 && <Divider component="li" />}
                    </React.Fragment>
                  ))}
                </List>
              )}
            </CardContent>
          </Card>
        </Box>

        {/* Signal Quality Panel */}
        <Box>
          <Card elevation={2} sx={{ height: '100%' }}>
            <CardContent>
              <Typography variant="h6" sx={{ fontWeight: 600, mb: 1 }}>{t("dashboard.signalQuality")}</Typography>
              
              {summary?.latestTelemetry && summary.latestTelemetry.filter(t => t.metricName === 'rssi').length > 0 ? (
                <List sx={{ p: 0 }}>
                  {summary.latestTelemetry
                    .filter(t => t.metricName === 'rssi')
                    .map((t, index, arr) => (
                      <React.Fragment key={`${t.deviceId}-${t.streamName}`}>
                        <ListItem sx={{ px: 0, py: 1.5, display: 'flex', justifyContent: 'space-between' }}>
                          <Button
                            variant="text"
                            size="small"
                            onClick={() => navigate(`/devices/${t.deviceId}`)}
                            sx={{ minWidth: 'auto', p: 0, textTransform: 'none', textDecoration: 'underline' }}
                          >
                            {t.deviceId.substring(0, 8)}...
                          </Button>
                          <SignalBar rssi={t.latestValue} />
                        </ListItem>
                        {index < arr.length - 1 && <Divider component="li" />}
                      </React.Fragment>
                    ))}
                </List>
              ) : (
                <Typography color="text.secondary" align="center" sx={{ py: 4 }}>{t("dashboard.noSignalData")}</Typography>
              )}
            </CardContent>
          </Card>
        </Box>
      </Box>

      {/* Recent Events Timeline */}
      {summary?.recentEvents && summary.recentEvents.length > 0 && (
        <Card elevation={2}>
          <CardContent>
            <Typography variant="h6" sx={{ fontWeight: 600, mb: 1 }}>{t("dashboard.recentEvents")}</Typography>
            <List sx={{ p: 0 }}>
              {summary.recentEvents.slice(0, 10).map((evt, i, arr) => (
                <React.Fragment key={i}>
                  <ListItem sx={{ px: 0, py: 1.5 }}>
                    <Box sx={{ width: 12, height: 12, borderRadius: '50%', bgcolor: `${getSeverityColor(evt.severity)}.main`, mr: 2, flexShrink: 0 }} />
                    <ListItemText
                      primary={<Typography variant="body2" sx={{ fontWeight: 600 }}>{evt.message}</Typography>}
                      secondary={
                        <Typography variant="caption" color="text.secondary">
                          {evt.eventType} - {new Date(evt.timestamp).toLocaleString()}
                        </Typography>
                      }
                    />
                  </ListItem>
                  {i < arr.length - 1 && <Divider component="li" />}
                </React.Fragment>
              ))}
            </List>
          </CardContent>
        </Card>
      )}
    </Box>
  );
}
