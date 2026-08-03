import React from 'react';
import { useNavigate } from 'react-router-dom';
import { useDashboardSummary, useActiveIncidents } from '../hooks/useDashboard';
import {
  Box,
  Typography,
  Paper,
  Button,
  CircularProgress,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Chip,
} from '@mui/material';

function StatusCard({ label, value, color }: { label: string; value: number | string; color: string }) {
  return (
    <Paper elevation={2} sx={{ p: { xs: 1.5, sm: 2.5 }, border: '1px solid', borderColor: 'divider', flex: '1 1 0', minWidth: { xs: 120, sm: 180 } }}>
      <Typography variant="body2" color="text.secondary" sx={{ fontSize: { xs: '0.75rem', sm: '0.875rem' } }}>{label}</Typography>
      <Typography variant="h4" sx={{ fontWeight: 700, color, fontSize: { xs: '1.5rem', sm: '2rem' } }}>{value}</Typography>
    </Paper>
  );
}

function SignalBar({ rssi }: { rssi: number }) {
  const level = rssi >= 20 ? 'Excellent' : rssi >= 15 ? 'Good' : rssi >= 10 ? 'Fair' : rssi >= 5 ? 'Poor' : 'No Signal';
  const color = rssi >= 20 ? '#22c55e' : rssi >= 15 ? '#84cc16' : rssi >= 10 ? '#eab308' : rssi >= 5 ? '#f97316' : '#ef4444';
  const bars = Math.min(5, Math.max(1, Math.ceil(rssi / 5)));

  return (
    <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
      <Box sx={{ display: 'flex', gap: 0.375, alignItems: 'flex-end', height: 24 }}>
        {[1, 2, 3, 4, 5].map(i => (
          <Box key={i} sx={{ width: 6, height: `${(i / 5) * 100}%`, borderRadius: 0.25, backgroundColor: i <= bars ? color : 'divider' }} />
        ))}
      </Box>
      <Typography variant="caption" sx={{ color, fontSize: { xs: '0.7rem', sm: '0.75rem' } }}>{rssi} dBm ({level})</Typography>
    </Box>
  );
}

export function DashboardSummaryWidget() {
  const navigate = useNavigate();
  const { data, isLoading, error } = useDashboardSummary();
  const { data: incidents } = useActiveIncidents();

  if (isLoading) return <Box sx={{ color: 'text.secondary', p: 3 }}>Loading dashboard...</Box>;
  if (error) return <Box sx={{ color: 'error.main', p: 3 }}>Error loading dashboard</Box>;
  if (!data) return null;

  return (
    <Box>
      <Typography variant="h5" sx={{ fontWeight: 700, mb: 2, fontSize: { xs: '1.25rem', sm: '1.5rem' } }}>Dashboard Overview</Typography>

      <Box sx={{ display: 'flex', gap: 2, mb: 3, flexWrap: 'wrap' }}>
        <StatusCard label="Total Devices" value={data.totalDevices} color="#60a5fa" />
        <StatusCard label="Online" value={data.onlineDevices} color="#22c55e" />
        <StatusCard label="Offline" value={data.offlineDevices} color="#ef4444" />
        <StatusCard label="Active Incidents" value={data.activeIncidents} color="#f97316" />
      </Box>

      {data.latestTelemetry && data.latestTelemetry.length > 0 && (
        <Box sx={{ mb: 3 }}>
          <Typography variant="h6" sx={{ mb: 1.5, fontWeight: 600, fontSize: { xs: '1rem', sm: '1.25rem' } }}>Signal Quality</Typography>
          <Paper elevation={2} sx={{ p: { xs: 2, sm: 2.5 }, border: '1px solid', borderColor: 'divider' }}>
            {data.latestTelemetry
              .filter(t => t.metricName === 'rssi')
              .map(t => (
                <Box key={`${t.deviceId}-${t.streamName}`} sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', py: 1, borderBottom: '1px solid', borderColor: 'divider' }}>
                  <Button
                    onClick={() => navigate(`/devices/${t.deviceId}`)}
                    sx={{ textTransform: 'none', color: 'primary.main', fontSize: { xs: '0.8rem', sm: '0.875rem' } }}
                    size="small"
                  >
                    Device {t.deviceId.substring(0, 8)}...
                  </Button>
                  <SignalBar rssi={t.latestValue} />
                </Box>
              ))}
            {data.latestTelemetry.filter(t => t.metricName === 'rssi').length === 0 && (
              <Typography variant="body2" color="text.secondary">No signal data available</Typography>
            )}
          </Paper>
        </Box>
      )}

      {incidents && incidents.length > 0 && (
        <Box>
          <Typography variant="h6" sx={{ mb: 1.5, fontWeight: 600, fontSize: { xs: '1rem', sm: '1.25rem' } }}>Active Incidents</Typography>
          <Paper elevation={2} sx={{ p: { xs: 2, sm: 2.5 }, border: '1px solid', borderColor: 'divider' }}>
            {incidents.map(inc => (
              <Box key={inc.id} sx={{ display: 'flex', justifyContent: 'space-between', alignItems: { xs: 'flex-start', sm: 'center' }, py: 1.5, borderBottom: '1px solid', borderColor: 'divider', flexDirection: { xs: 'column', sm: 'row' }, gap: 1 }}>
                <Box>
                  <Typography variant="body2" sx={{ fontWeight: 600, fontSize: { xs: '0.85rem', sm: '0.875rem' } }}>{inc.title}</Typography>
                  <Typography variant="caption" color="text.secondary" sx={{ fontSize: { xs: '0.7rem', sm: '0.75rem' } }}>{inc.description}</Typography>
                </Box>
                <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                  <Button
                    size="small"
                    variant="outlined"
                    onClick={() => navigate(`/devices/${inc.deviceId}`)}
                    sx={{ fontSize: { xs: '0.7rem', sm: '0.75rem' }, minWidth: 0, px: 1 }}
                  >
                    View Device
                  </Button>
                  <Chip
                    label={inc.severity}
                    size="small"
                    color={inc.severity === 'Critical' ? 'error' : inc.severity === 'High' ? 'warning' : 'info'}
                    sx={{ fontSize: { xs: '0.65rem', sm: '0.75rem' }, fontWeight: 600 }}
                  />
                </Box>
              </Box>
            ))}
          </Paper>
        </Box>
      )}
    </Box>
  );
}

export function TelemetryChartWidget({ deviceId }: { deviceId: string }) {
  const navigate = useNavigate();
  const { data, isLoading } = useDashboardSummary();

  if (isLoading || !data) return null;

  const telemetry = data.latestTelemetry || [];

  return (
    <Paper elevation={2} sx={{ p: { xs: 2, sm: 2.5 }, border: '1px solid', borderColor: 'divider' }}>
      <Typography variant="h6" sx={{ mb: 2, fontWeight: 600, fontSize: { xs: '1rem', sm: '1.25rem' } }}>Latest Telemetry</Typography>
      <TableContainer>
        <Table size="small">
          <TableHead>
            <TableRow>
              <TableCell sx={{ fontWeight: 600, fontSize: { xs: '0.7rem', sm: '0.75rem' } }}>Stream</TableCell>
              <TableCell sx={{ fontWeight: 600, fontSize: { xs: '0.7rem', sm: '0.75rem' }, display: { xs: 'none', sm: 'table-cell' } }}>Metric</TableCell>
              <TableCell sx={{ fontWeight: 600, fontSize: { xs: '0.7rem', sm: '0.75rem' } }} align="right">Value</TableCell>
              <TableCell sx={{ fontWeight: 600, fontSize: { xs: '0.7rem', sm: '0.75rem' } }} align="right">Device</TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {telemetry.map((t, i) => (
              <TableRow key={i}>
                <TableCell sx={{ fontSize: { xs: '0.75rem', sm: '0.875rem' } }}>{t.streamName}</TableCell>
                <TableCell sx={{ fontSize: { xs: '0.75rem', sm: '0.875rem' }, display: { xs: 'none', sm: 'table-cell' } }}>{t.metricName}</TableCell>
                <TableCell align="right" sx={{ color: 'primary.main', fontWeight: 600, fontSize: { xs: '0.75rem', sm: '0.875rem' } }}>
                  {t.latestValue != null ? t.latestValue.toFixed(1) : '-'}
                </TableCell>
                <TableCell align="right">
                  <Button
                    size="small"
                    onClick={() => navigate(`/devices/${t.deviceId}`)}
                    sx={{ textTransform: 'none', fontSize: { xs: '0.7rem', sm: '0.75rem' }, minWidth: 0, px: 0 }}
                  >
                    View
                  </Button>
                </TableCell>
              </TableRow>
            ))}
            {telemetry.length === 0 && (
              <TableRow>
                <TableCell colSpan={4} align="center" sx={{ py: 3, color: 'text.secondary', fontSize: { xs: '0.8rem', sm: '0.875rem' } }}>
                  No telemetry data yet. Connect a device to start receiving data.
                </TableCell>
              </TableRow>
            )}
          </TableBody>
        </Table>
      </TableContainer>
    </Paper>
  );
}

export function EventsTimelineWidget() {
  const { data } = useDashboardSummary();

  if (!data) return null;

  const events = data.recentEvents || [];

  return (
    <Paper elevation={2} sx={{ p: { xs: 2, sm: 2.5 }, border: '1px solid', borderColor: 'divider' }}>
      <Typography variant="h6" sx={{ mb: 2, fontWeight: 600, fontSize: { xs: '1rem', sm: '1.25rem' } }}>Recent Events</Typography>
      {events.length === 0 ? (
        <Typography variant="body2" color="text.secondary" sx={{ textAlign: 'center', py: 3, fontSize: { xs: '0.8rem', sm: '0.875rem' } }}>
          No events recorded yet. Events appear as devices connect and send telemetry.
        </Typography>
      ) : (
        <Box sx={{ position: 'relative', pl: 2.5 }}>
          <Box sx={{ position: 'absolute', left: 0.75, top: 0, bottom: 0, width: 2, backgroundColor: 'divider' }} />
          {events.map((evt, i) => (
            <Box key={i} sx={{ position: 'relative', mb: 2, pl: 2 }}>
              <Box sx={{
                position: 'absolute', left: -2.125, top: 0.75, width: 10, height: 10, borderRadius: '50%',
                backgroundColor: evt.severity === 'Critical' ? 'error.main' : evt.severity === 'High' ? 'warning.main' : evt.severity === 'Medium' ? 'info.main' : 'success.main',
              }} />
              <Typography variant="body2" sx={{ fontWeight: 600, fontSize: { xs: '0.8rem', sm: '0.875rem' } }}>{evt.eventType}</Typography>
              <Typography variant="caption" color="text.secondary" sx={{ fontSize: { xs: '0.7rem', sm: '0.75rem' } }}>{evt.message}</Typography>
              <Typography variant="caption" color="text.secondary" sx={{ display: 'block', fontSize: { xs: '0.65rem', sm: '0.7rem' } }}>
                {new Date(evt.timestamp).toLocaleString()}
              </Typography>
            </Box>
          ))}
        </Box>
      )}
    </Paper>
  );
}
