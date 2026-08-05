import React, { useState, useEffect, useRef, useCallback } from 'react';
import { useTranslation } from 'react-i18next';
import Softphone from '../components/Softphone';
import { useParams, useNavigate } from 'react-router-dom';
import { useDeviceDetails } from '../hooks/useDashboard';
import { useDeleteDevice } from '../hooks/useDevices';
import { api } from '../api/client';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import CommandsTab from '../components/CommandsTab';
import { useAuth } from '../auth/AuthContext';
import { ConfirmModal } from '../components/ConfirmModal';
import {
  Box,
  Typography,
  Button,
  Paper,
  Chip,
  IconButton,
  TextField,
  CircularProgress,
  Alert,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Tab,
  Tabs,
} from '@mui/material';
import ArrowBackIcon from '@mui/icons-material/ArrowBack';
import EditIcon from '@mui/icons-material/Edit';
import DeleteIcon from '@mui/icons-material/Delete';
import DownloadIcon from '@mui/icons-material/Download';
import PhoneIcon from '@mui/icons-material/Phone';
import MicIcon from '@mui/icons-material/Mic';
import FiberManualRecordIcon from '@mui/icons-material/FiberManualRecord';

const statusColors: Record<string, "default" | "primary" | "secondary" | "error" | "info" | "success" | "warning"> = {
  Online: 'success',
  Offline: 'default',
  Degraded: 'warning',
  Maintenance: 'warning',
  Decommissioned: 'error',
};

const commandStatusColors: Record<string, "default" | "primary" | "secondary" | "error" | "info" | "success" | "warning"> = {
  Completed: 'success',
  Failed: 'error',
  TimedOut: 'warning',
  InProgress: 'info',
  Dispatched: 'secondary',
  Pending: 'default',
};

const severityColors: Record<string, "default" | "primary" | "secondary" | "error" | "info" | "success" | "warning"> = {
  Critical: 'error',
  High: 'warning',
  Medium: 'warning',
  Low: 'success',
  default: 'default',
};

function InfoRow({ label, value }: { label: string; value: string | null | undefined }) {
  return (
    <Box sx={{ display: 'flex', justifyContent: 'space-between', py: 1, borderBottom: '1px solid', borderColor: 'divider' }}>
      <Typography variant="body2" color="text.secondary" sx={{ fontSize: { xs: '0.8rem', sm: '0.875rem' } }}>{label}</Typography>
      <Typography variant="body2" sx={{ fontWeight: 500, fontSize: { xs: '0.8rem', sm: '0.875rem' } }}>{value || '-'}</Typography>
    </Box>
  );
}

function StatCard({ label, value, color }: { label: string; value: number | string; color: string }) {
  return (
    <Paper elevation={2} sx={{ p: { xs: 1.5, sm: 2 }, textAlign: 'center', border: '1px solid', borderColor: 'divider', flex: '1 1 0', minWidth: { xs: 100, sm: 140 } }}>
      <Typography variant="h4" sx={{ fontWeight: 700, color, fontSize: { xs: '1.25rem', sm: '1.75rem' } }}>{value}</Typography>
      <Typography variant="caption" color="text.secondary" sx={{ fontSize: { xs: '0.7rem', sm: '0.75rem' } }}>{label}</Typography>
    </Paper>
  );
}

function AudioPlayerWithControls({ src }: { src: string }) {
  const audioRef = useRef<HTMLAudioElement>(null);
  const handleSeek = (amount: number) => {
    if (audioRef.current) audioRef.current.currentTime += amount;
  };
  return (
    <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.5, p: 0.5, border: '1px solid', borderColor: 'divider', borderRadius: 1 }}>
      <Button size="small" onClick={() => handleSeek(-10)} sx={{ minWidth: 0, px: 1, fontSize: '0.7rem' }}>-10s</Button>
      <audio ref={audioRef} controls src={src} preload="none" style={{ height: 28, outline: 'none' }} />
      <Button size="small" onClick={() => handleSeek(10)} sx={{ minWidth: 0, px: 1, fontSize: '0.7rem' }}>+10s</Button>
    </Box>
  );
}

export default function DeviceDetailPage() {
  const { t } = useTranslation();
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const { hasPermission } = useAuth();
  const { data, isLoading, error } = useDeviceDetails(id || '');
  const deleteDevice = useDeleteDevice();
  const queryClient = useQueryClient();
  const [activeTab, setActiveTab] = useState(0);
  const [phoneNumber, setPhoneNumber] = useState('');
  const canUpdate = hasPermission('device:update');
  const canDelete = hasPermission('device:delete');



  const deleteRecordingMutation = useMutation({
    mutationFn: (recordingId: string) => api.deleteRecording(recordingId),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['recordings', id] });
    }
  });  const [confirmOpen, setConfirmOpen] = useState(false);
  const confirmDelete = async () => {
    await deleteDevice.mutateAsync(id || '', { onSuccess: () => navigate('/devices') });
    setConfirmOpen(false);
  };
  const canCommand = hasPermission('device:command');
  const sendCommandMutation = useMutation({
    mutationFn: ({ commandType, parameters }: { commandType: string; parameters?: Record<string, any> }) =>
      api.sendCommand(id || '', commandType, parameters),
    onSuccess: (_data, variables) => {
      queryClient.invalidateQueries({ queryKey: ['activeCall', id] });
      queryClient.invalidateQueries({ queryKey: ['deviceDetails', id] });
      if (variables.commandType === 'ATH') {
        // After hangup, poll activeCall several times quickly to catch state change
        setTimeout(() => queryClient.invalidateQueries({ queryKey: ['activeCall', id] }), 500);
        setTimeout(() => queryClient.invalidateQueries({ queryKey: ['activeCall', id] }), 1500);
        setTimeout(() => queryClient.invalidateQueries({ queryKey: ['activeCall', id] }), 3000);
      } else {
        setTimeout(() => queryClient.invalidateQueries({ queryKey: ['deviceDetails', id] }), 2000);
      }
    },
    onError: (_err, variables) => {
      // If ATD command fails, reset optimistic call state
      if (variables.commandType === 'ATD') {
        setAmiCallActive(false);
      }
    },
  });

  const { data: schedules = [] } = useQuery({ queryKey: ['schedules', id], queryFn: () => api.getSchedules(id || ''), enabled: !!id });
  const { data: recordings = [], isLoading: isRecordingsLoading } = useQuery({ queryKey: ['recordings', id], queryFn: () => api.getRecordings(id || ''), enabled: !!id });

  const [showScheduleForm, setShowScheduleForm] = useState(false);
  const [scheduleForm, setScheduleForm] = useState({
    name: 'Free Inmarsat 24h', phoneNumber: '+870776999999',
    startDate: new Date().toISOString().split('T')[0], endDate: new Date(Date.now() + 86400000).toISOString().split('T')[0],
    callDurationSeconds: 300, restDurationSeconds: 300,
    activeDays: ['Mon','Tue','Wed','Thu','Fri','Sat','Sun'], dayStartTime: '', dayEndTime: '',
  });

  const createScheduleMutation = useMutation({
    mutationFn: () => api.createSchedule({
      deviceId: id || '', phoneNumber: scheduleForm.phoneNumber, name: scheduleForm.name, isEnabled: true,
      startDate: scheduleForm.startDate + 'T00:00:00', endDate: scheduleForm.endDate + 'T23:59:59',
      callDurationSeconds: scheduleForm.callDurationSeconds, restDurationSeconds: scheduleForm.restDurationSeconds,
      activeDays: scheduleForm.activeDays.join(','), dayStartTime: scheduleForm.dayStartTime || null, dayEndTime: scheduleForm.dayEndTime || null,
    }),
    onSuccess: () => { queryClient.invalidateQueries({ queryKey: ['schedules', id] }); setShowScheduleForm(false); },
  });

  const toggleScheduleMutation = useMutation({ mutationFn: (scheduleId: string) => api.toggleSchedule(scheduleId), onSuccess: () => queryClient.invalidateQueries({ queryKey: ['schedules', id] }) });
  const deleteScheduleMutation = useMutation({ mutationFn: (scheduleId: string) => api.deleteSchedule(scheduleId), onSuccess: () => queryClient.invalidateQueries({ queryKey: ['schedules', id] }) });

  const [callDuration, setCallDuration] = useState(0);
  const [amiCallActive, setAmiCallActive] = useState(false);
  const [currentPhoneNumber, setCurrentPhoneNumber] = useState<string>('');
  const [recentHangup, setRecentHangup] = useState(false);
  const callStartedAtRef = useRef<number | null>(null);

  const { data: activeCall } = useQuery({ queryKey: ['activeCall', id], queryFn: () => api.getActiveCall(id || ''), refetchInterval: 1000, enabled: !!id });

  const { device, recentTelemetry, recentCommands, activeIncidents, stats } = data ?? ({} as any);
  const callActive = recentTelemetry?.find((t: any) => t.streamName === 'call-status' && t.metricName === 'call-active');
  const isInCall = (amiCallActive || (callActive && callActive.value === 1)) && !recentHangup;

  useEffect(() => {
    if (activeCall && typeof activeCall.isActive === 'boolean') {
      setAmiCallActive(activeCall.isActive);
      if (activeCall.isActive) {
        if (activeCall.startedAt) {
          if (callStartedAtRef.current === null) {
            const backendElapsed = activeCall.elapsedSeconds || 0;
            callStartedAtRef.current = Date.now() - (backendElapsed * 1000);
          }
          if (activeCall.phoneNumber) setCurrentPhoneNumber(activeCall.phoneNumber);
        } else { callStartedAtRef.current = null; setCurrentPhoneNumber(''); }
      } else { callStartedAtRef.current = null; setCurrentPhoneNumber(''); }
    }
  }, [activeCall]);

  const rssi = recentTelemetry?.find((t: any) => t.metricName === 'rssi');
  const ber = recentTelemetry?.find((t: any) => t.metricName === 'ber');

  useEffect(() => {
    if (isInCall) {
      const tick = () => { if (callStartedAtRef.current) setCallDuration(Math.max(0, Math.floor((Date.now() - callStartedAtRef.current) / 1000))); };
      tick();
      const interval = setInterval(tick, 1000);
      return () => clearInterval(interval);
    } else { setCallDuration(0); }
  }, [isInCall, activeCall]);

  const formatDuration = (seconds: number) => {
    const m = Math.floor(seconds / 60); const s = seconds % 60;
    return `${m.toString().padStart(2, '0')}:${s.toString().padStart(2, '0')}`;
  };

  if (isLoading) return <Box sx={{ p: 3, color: 'text.secondary' }}>Loading device details...</Box>;
  if (error) return <Box sx={{ p: 3, color: 'error.main' }}>Error loading device details</Box>;
  if (!data) return <Box sx={{ p: 3, color: 'text.secondary' }}>Device not found</Box>;

  return (
    <Box sx={{ px: { xs: 0, sm: 0 } }}>
      {/* Header */}
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: { xs: 'flex-start', sm: 'center' }, mb: 3, flexDirection: { xs: 'column', sm: 'row' }, gap: 2 }}>
        <Box sx={{ display: 'flex', alignItems: 'center', gap: 2 }}>
          <IconButton onClick={() => navigate('/devices')} size="small" sx={{ border: 1, borderColor: 'divider' }}>
            <ArrowBackIcon fontSize="small" />
          </IconButton>
          <Box>
            <Typography variant="h5" sx={{ fontWeight: 700, fontSize: { xs: '1.25rem', sm: '1.5rem' } }}>{device.deviceName}</Typography>
            <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', mt: 0.5 }}>
              <Chip label={device.status} size="small" color={statusColors[device.status] || 'default'} sx={{ fontWeight: 600, fontSize: { xs: '0.7rem', sm: '0.75rem' } }} />
              <Typography variant="caption" color="text.secondary">{device.serialNumber}</Typography>
            </Box>
          </Box>
        </Box>
        <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
          {rssi && (
            <Paper elevation={0} sx={{ px: 1.5, py: 1, textAlign: 'center', border: '1px solid', borderColor: 'divider' }}>
              <Typography variant="body1" sx={{ fontWeight: 700, color: rssi.value >= 20 ? 'success.main' : rssi.value >= 10 ? 'warning.main' : 'error.main', fontSize: { xs: '1rem', sm: '1.125rem' } }}>{rssi.value}</Typography>
              <Typography variant="caption" color="text.secondary" sx={{ fontSize: '0.65rem' }}>RSSI</Typography>
            </Paper>
          )}
          {ber !== undefined && (
            <Paper elevation={0} sx={{ px: 1.5, py: 1, textAlign: 'center', border: '1px solid', borderColor: 'divider' }}>
              <Typography variant="body1" sx={{ fontWeight: 700, color: ber.value === 0 ? 'success.main' : 'warning.main', fontSize: { xs: '1rem', sm: '1.125rem' } }}>{ber.value}</Typography>
              <Typography variant="caption" color="text.secondary" sx={{ fontSize: '0.65rem' }}>BER</Typography>
            </Paper>
          )}
          {canUpdate && <Button variant="outlined" size="small" startIcon={<EditIcon />} onClick={() => navigate(`/devices/${id}/edit`)} sx={{ fontSize: { xs: '0.75rem', sm: '0.8rem' } }}>{t('device.edit')}</Button>}
          {canDelete && <Button variant="outlined" size="small" color="error" startIcon={<DeleteIcon />} onClick={() => setConfirmOpen(true)} sx={{ fontSize: { xs: '0.75rem', sm: '0.8rem' } }}>Delete</Button>}
        </Box>
      </Box>

      {/* Phone Dialpad & Softphone */}
      <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 3, mb: 3, alignItems: 'flex-start' }}>
        {/* Dialer */}
        <Paper elevation={2} sx={{ p: { xs: 2, sm: 2.5 }, flex: '1 1 300px', maxWidth: { xs: '100%', sm: 380 }, border: '1px solid', borderColor: isInCall ? 'success.main' : 'divider', boxShadow: isInCall ? '0 0 30px rgba(34,197,94,0.1)' : 'none' }}>
          {isInCall && (
            <Box sx={{ textAlign: 'center', mb: 2 }}>
              <Chip icon={<FiberManualRecordIcon sx={{ color: 'success.main', animation: 'pulse 1.5s ease-in-out infinite' }} />} label={`Llamada en curso${currentPhoneNumber ? ` a ${currentPhoneNumber}` : ''}`} color="success" variant="outlined" sx={{ fontWeight: 600 }} />
              <Typography variant="h5" sx={{ fontFamily: 'monospace', fontWeight: 700, color: 'success.main', mt: 1 }}>{formatDuration(callDuration)}</Typography>
            </Box>
          )}
          <Paper variant="outlined" sx={{ p: 1.5, mb: 2, textAlign: 'right', minHeight: 44, display: 'flex', alignItems: 'center', justifyContent: 'flex-end' }}>
            <Typography variant="h6" sx={{ fontFamily: 'monospace', color: isInCall ? 'success.main' : 'text.primary', fontWeight: 500 }}>
              {phoneNumber || <span style={{ color: 'var(--text-secondary)' }}>{t('dialer.enterNumber')}</span>}
            </Typography>
          </Paper>
          <Box sx={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 1, mb: 2 }}>
            <Button variant="outlined" size="small" onClick={() => setPhoneNumber('+870776999999')} disabled={isInCall} startIcon={<PhoneIcon />} sx={{ textTransform: 'none', fontSize: { xs: '0.7rem', sm: '0.75rem' } }}>{t('dialer.freeInmarsat')}</Button>
            <Button variant="outlined" size="small" onClick={() => setPhoneNumber('+870776591234')} disabled={isInCall} startIcon={<MicIcon />} sx={{ textTransform: 'none', fontSize: { xs: '0.7rem', sm: '0.75rem' } }}>{t('dialer.voicemail')}</Button>
          </Box>
          <Box sx={{ display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gap: 1, mb: 2 }}>
            {['1','2','3','4','5','6','7','8','9','*','0','#'].map(key => (
              <Button key={key} variant="outlined" onClick={() => { if (!isInCall) setPhoneNumber(p => p + key); }} disabled={isInCall} sx={{ minWidth: 0, py: 1.5, fontSize: { xs: '1rem', sm: '1.125rem' }, fontWeight: 500 }}>{key}</Button>
            ))}
          </Box>
          <Box sx={{ display: 'flex', gap: 1 }}>
            <Button variant="outlined" onClick={() => setPhoneNumber(p => p.slice(0, -1))} disabled={isInCall || !phoneNumber} sx={{ flex: 1, fontSize: { xs: '0.75rem', sm: '0.875rem' } }}>&#9003; {t('dialer.del')}</Button>
            <Button variant="contained" color={isInCall || (sendCommandMutation.isPending && sendCommandMutation.variables?.commandType === 'ATH') ? 'error' : 'success'} onClick={() => {
              if (isInCall) {
                setRecentHangup(true);
                sendCommandMutation.mutate({ commandType: 'ATH' }, {
                  onSettled: () => setTimeout(() => setRecentHangup(false), 20000)
                });
              }
              else if (phoneNumber) { setAmiCallActive(true); sendCommandMutation.mutate({ commandType: 'ATD', parameters: { number: phoneNumber } }); }
            }} disabled={(!isInCall && !phoneNumber) || sendCommandMutation.isPending} sx={{ flex: 2, fontSize: { xs: '0.875rem', sm: '1rem' }, fontWeight: 700 }}>
              {sendCommandMutation.isPending 
                ? (sendCommandMutation.variables?.commandType === 'ATH' ? 'Colgando...' : 'Llamando...') 
                : (isInCall ? 'Hang Up' : `${t('dialer.call')}`)}
            </Button>
            <Button variant="outlined" onClick={() => setPhoneNumber('')} disabled={isInCall || !phoneNumber} sx={{ flex: 1, fontSize: { xs: '0.75rem', sm: '0.875rem' } }}>{t('dialer.clear')}</Button>
          </Box>
        </Paper>
        {/* Softphone */}
        <Box sx={{ flex: '1 1 300px', maxWidth: { xs: '100%', sm: 380 } }}>
          <Softphone isInCall={isInCall} activeChannel={activeCall?.channel} />
        </Box>
      </Box>

      {/* Stats */}
      <Box sx={{ display: 'flex', gap: 2, mb: 3, flexWrap: 'wrap' }}>
        <StatCard label="Total Commands" value={stats.totalCommands} color="#60a5fa" />
        <StatCard label="Commands (24h)" value={stats.commandsLast24h} color="#a78bfa" />
        <StatCard label="Successful" value={stats.successfulCommands} color="#22c55e" />
        <StatCard label="Failed" value={stats.failedCommands} color="#ef4444" />
        <StatCard label="Active Incidents" value={stats.activeIncidents} color="#f97316" />
      </Box>

      {/* Tabs */}
      <Tabs value={activeTab} onChange={(_, v) => setActiveTab(v)} sx={{ mb: 3, borderBottom: 1, borderColor: 'divider', minHeight: 40, '& .MuiTab-root': { minHeight: 40, textTransform: 'none', fontWeight: 500, fontSize: { xs: '0.8rem', sm: '0.875rem' } } }}>
        <Tab label="Overview" />
        <Tab label="Commands" />
        <Tab label="Schedule" />
        <Tab label="Recordings" />
      </Tabs>

      {activeTab === 0 && (
        <>
          <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', md: '1fr 1fr' }, gap: 3, mb: 3 }}>
            <Paper elevation={2} sx={{ p: { xs: 2, sm: 2.5 }, border: '1px solid', borderColor: 'divider' }}>
              <Typography variant="h6" sx={{ mb: 2, fontWeight: 600, fontSize: { xs: '1rem', sm: '1.25rem' } }}>{t('device.information')}</Typography>
              <InfoRow label="Device Name" value={device.deviceName} />
              <InfoRow label="Serial Number" value={device.serialNumber} />
              <InfoRow label="Model" value={device.model} />
              <InfoRow label="Manufacturer" value={device.manufacturer} />
              <InfoRow label="Firmware Version" value={device.firmwareVersion} />
              <InfoRow label="Device Type" value={device.deviceTypeId} />
              <InfoRow label="Description" value={device.description} />
              <InfoRow label="Location" value={device.deviceLocation} />
              <InfoRow label="Adapter" value={device.adapterId} />
              <InfoRow label="Last Seen" value={device.lastSeenAt ? new Date(device.lastSeenAt).toLocaleString() : null} />
              <InfoRow label="Created At" value={new Date(device.createdAt).toLocaleString()} />
            </Paper>
            <Paper elevation={2} sx={{ p: { xs: 2, sm: 2.5 }, border: '1px solid', borderColor: 'divider' }}>
              <Typography variant="h6" sx={{ mb: 2, fontWeight: 600, fontSize: { xs: '1rem', sm: '1.25rem' } }}>{t('device.recentTelemetry')}</Typography>
              {recentTelemetry.length === 0 ? (
                <Typography variant="body2" color="text.secondary" sx={{ textAlign: 'center', py: 3 }}>No telemetry data yet.</Typography>
              ) : (
                <Box sx={{ maxHeight: 400, overflowY: 'auto' }}>
                  <TableContainer>
                    <Table size="small">
                      <TableHead><TableRow>
                        <TableCell sx={{ fontWeight: 600, fontSize: { xs: '0.7rem', sm: '0.75rem' } }}>Stream</TableCell>
                        <TableCell sx={{ fontWeight: 600, fontSize: { xs: '0.7rem', sm: '0.75rem' }, display: { xs: 'none', sm: 'table-cell' } }}>Metric</TableCell>
                        <TableCell sx={{ fontWeight: 600, fontSize: { xs: '0.7rem', sm: '0.75rem' } }} align="right">Value</TableCell>
                        <TableCell sx={{ fontWeight: 600, fontSize: { xs: '0.7rem', sm: '0.75rem' }, display: { xs: 'none', md: 'table-cell' } }} align="right">Time</TableCell>
                      </TableRow></TableHead>
                      <TableBody>
                        {recentTelemetry.map((t: any) => (
                          <TableRow key={t.id}>
                            <TableCell sx={{ fontSize: { xs: '0.75rem', sm: '0.8rem' } }}>{t.streamName}</TableCell>
                            <TableCell sx={{ fontSize: { xs: '0.75rem', sm: '0.8rem' }, display: { xs: 'none', sm: 'table-cell' } }}>{t.metricName}</TableCell>
                            <TableCell align="right" sx={{ color: 'primary.main', fontWeight: 600, fontSize: { xs: '0.75rem', sm: '0.8rem' } }}>{t.value != null ? t.value.toFixed(1) : '-'} {t.unit}</TableCell>
                            <TableCell align="right" sx={{ color: 'text.secondary', fontSize: { xs: '0.7rem', sm: '0.75rem' }, display: { xs: 'none', md: 'table-cell' } }}>{new Date(t.timestamp).toLocaleTimeString()}</TableCell>
                          </TableRow>
                        ))}
                      </TableBody>
                    </Table>
                  </TableContainer>
                </Box>
              )}
            </Paper>
          </Box>
          <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', md: '1fr 1fr' }, gap: 3 }}>
            <Paper elevation={2} sx={{ p: { xs: 2, sm: 2.5 }, border: '1px solid', borderColor: 'divider' }}>
              <Typography variant="h6" sx={{ mb: 2, fontWeight: 600, fontSize: { xs: '1rem', sm: '1.25rem' } }}>{t('device.recentCommands')}</Typography>
              {recentCommands.length === 0 ? (
                <Typography variant="body2" color="text.secondary" sx={{ textAlign: 'center', py: 3 }}>No commands sent yet.</Typography>
              ) : (
                <Box sx={{ maxHeight: 300, overflowY: 'auto' }}>
                  {recentCommands.map((cmd: any) => (
                    <Box key={cmd.id} sx={{ py: 1.5, borderBottom: '1px solid', borderColor: 'divider' }}>
                      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                        <Typography variant="body2" sx={{ fontWeight: 500, fontSize: { xs: '0.8rem', sm: '0.875rem' } }}>{cmd.commandType}</Typography>
                        <Chip label={cmd.status} size="small" color={commandStatusColors[cmd.status] || 'default'} sx={{ fontSize: { xs: '0.65rem', sm: '0.7rem' } }} />
                      </Box>
                      <Typography variant="caption" color="text.secondary" sx={{ fontSize: { xs: '0.65rem', sm: '0.75rem' } }}>
                        {new Date(cmd.sentAt).toLocaleString()} {cmd.executionTime && `(${(cmd.executionTime.totalSeconds || 0).toFixed(1)}s)`}
                      </Typography>
                      {cmd.errorMessage && <Typography variant="caption" color="error.main" sx={{ display: 'block', fontSize: { xs: '0.65rem', sm: '0.75rem' } }}>{cmd.errorMessage}</Typography>}
                    </Box>
                  ))}
                </Box>
              )}
            </Paper>
            <Paper elevation={2} sx={{ p: { xs: 2, sm: 2.5 }, border: '1px solid', borderColor: 'divider' }}>
              <Typography variant="h6" sx={{ mb: 2, fontWeight: 600, fontSize: { xs: '1rem', sm: '1.25rem' } }}>Active Incidents</Typography>
              {activeIncidents.length === 0 ? (
                <Typography variant="body2" color="text.secondary" sx={{ textAlign: 'center', py: 3 }}>No active incidents.</Typography>
              ) : (
                <Box sx={{ maxHeight: 300, overflowY: 'auto' }}>
                  {activeIncidents.map((inc: any) => (
                    <Box key={inc.id} sx={{ py: 1.5, borderBottom: '1px solid', borderColor: 'divider' }}>
                      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                        <Typography variant="body2" sx={{ fontWeight: 500, fontSize: { xs: '0.8rem', sm: '0.875rem' } }}>{inc.title}</Typography>
                        <Chip label={inc.severity} size="small" color={severityColors[inc.severity] || 'default'} sx={{ fontSize: { xs: '0.65rem', sm: '0.7rem' } }} />
                      </Box>
                      <Typography variant="caption" color="text.secondary" sx={{ fontSize: { xs: '0.7rem', sm: '0.75rem' } }}>{inc.description}</Typography>
                      <Typography variant="caption" color="text.secondary" sx={{ display: 'block', fontSize: { xs: '0.65rem', sm: '0.7rem' } }}>{new Date(inc.createdAt).toLocaleString()}</Typography>
                    </Box>
                  ))}
                </Box>
              )}
            </Paper>
          </Box>
        </>
      )}

      {activeTab === 1 && <CommandsTab deviceId={id || ''} canExecute={canCommand} />}

      {activeTab === 2 && (
        <Box sx={{ maxWidth: 800 }}>
          <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 2, flexDirection: { xs: 'column', sm: 'row' }, gap: 1 }}>
            <Typography variant="h6" sx={{ fontWeight: 600, fontSize: { xs: '1rem', sm: '1.25rem' } }}>Scheduled Calls</Typography>
            {canUpdate && <Button variant="contained" size="small" onClick={() => setShowScheduleForm(!showScheduleForm)}>{showScheduleForm ? 'Cancel' : '+ New Schedule'}</Button>}
          </Box>
          {showScheduleForm && (
            <Paper sx={{ p: { xs: 2, sm: 2.5 }, mb: 3, border: '1px solid', borderColor: 'divider' }}>
              <Typography variant="subtitle1" sx={{ mb: 2, fontWeight: 600 }}>New Schedule</Typography>
              <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', sm: '1fr 1fr' }, gap: 2, mb: 2 }}>
                <TextField label="Name" size="small" value={scheduleForm.name} onChange={e => setScheduleForm(p => ({...p, name: e.target.value}))} />
                <TextField label="Phone Number" size="small" value={scheduleForm.phoneNumber} onChange={e => setScheduleForm(p => ({...p, phoneNumber: e.target.value}))} />
                <TextField label="Start Date" type="date" size="small" slotProps={{ inputLabel: { shrink: true } }} value={scheduleForm.startDate} onChange={e => setScheduleForm(p => ({...p, startDate: e.target.value}))} />
                <TextField label="End Date" type="date" size="small" slotProps={{ inputLabel: { shrink: true } }} value={scheduleForm.endDate} onChange={e => setScheduleForm(p => ({...p, endDate: e.target.value}))} />
                <TextField label="Call Duration (s)" type="number" size="small" value={scheduleForm.callDurationSeconds} onChange={e => setScheduleForm(p => ({...p, callDurationSeconds: parseInt(e.target.value) || 300}))} />
                <TextField label="Rest Duration (s)" type="number" size="small" value={scheduleForm.restDurationSeconds} onChange={e => setScheduleForm(p => ({...p, restDurationSeconds: parseInt(e.target.value) || 300}))} />
                <TextField label="Start Time" type="time" size="small" slotProps={{ inputLabel: { shrink: true } }} value={scheduleForm.dayStartTime} onChange={e => setScheduleForm(p => ({...p, dayStartTime: e.target.value}))} />
                <TextField label="End Time" type="time" size="small" slotProps={{ inputLabel: { shrink: true } }} value={scheduleForm.dayEndTime} onChange={e => setScheduleForm(p => ({...p, dayEndTime: e.target.value}))} />
              </Box>
              <Box sx={{ mb: 2 }}>
                <Typography variant="caption" color="text.secondary" sx={{ mb: 1, display: 'block' }}>Active Days</Typography>
                <Box sx={{ display: 'flex', gap: 0.5, flexWrap: 'wrap' }}>
                  {['Mon','Tue','Wed','Thu','Fri','Sat','Sun'].map(day => (
                    <Chip key={day} label={day} size="small" onClick={() => setScheduleForm(p => ({...p, activeDays: p.activeDays.includes(day) ? p.activeDays.filter(d => d !== day) : [...p.activeDays, day]}))} color={scheduleForm.activeDays.includes(day) ? 'primary' : 'default'} variant={scheduleForm.activeDays.includes(day) ? 'filled' : 'outlined'} sx={{ fontSize: '0.7rem' }} />
                  ))}
                </Box>
              </Box>
              <Button variant="contained" color="success" onClick={() => createScheduleMutation.mutate()} disabled={createScheduleMutation.isPending} sx={{ width: { xs: '100%', sm: 'auto' } }}>
                {createScheduleMutation.isPending ? 'Creating...' : 'Create & Start Schedule'}
              </Button>
            </Paper>
          )}
          {schedules.length === 0 ? (
            <Paper sx={{ p: 4, textAlign: 'center', border: '1px solid', borderColor: 'divider' }}>
              <Typography variant="body2" color="text.secondary">No schedules configured. Create one to automate calls.</Typography>
            </Paper>
          ) : (
            <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
              {(schedules as any[]).map((s: any) => (
                <Paper key={s.id} sx={{ p: { xs: 2, sm: 2.5 }, border: '1px solid', borderColor: s.isEnabled ? 'success.main' : 'divider' }}>
                  <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 1, flexDirection: { xs: 'column', sm: 'row' }, gap: 1 }}>
                    <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, flexWrap: 'wrap' }}>
                      <Chip label={s.isEnabled ? 'ACTIVE' : 'PAUSED'} size="small" color={s.isEnabled ? 'success' : 'default'} sx={{ fontWeight: 600, fontSize: '0.7rem' }} />
                      <Typography variant="body2" sx={{ fontWeight: 600 }}>{s.name}</Typography>
                      <Typography variant="caption" color="text.secondary">{s.phoneNumber}</Typography>
                    </Box>
                    <Box sx={{ display: 'flex', gap: 1 }}>
                      <Button size="small" variant="outlined" color={s.isEnabled ? 'warning' : 'success'} onClick={() => toggleScheduleMutation.mutate(s.id)} sx={{ fontSize: '0.7rem' }}>{s.isEnabled ? 'Pause' : 'Resume'}</Button>
                      {canDelete && <Button size="small" variant="outlined" color="error" onClick={() => { if (confirm('Delete this schedule?')) deleteScheduleMutation.mutate(s.id); }} sx={{ fontSize: '0.7rem' }}>Delete</Button>}
                    </Box>
                  </Box>
                  <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr 1fr', sm: 'repeat(4, 1fr)' }, gap: 1, mt: 1 }}>
                    <Typography variant="caption" color="text.secondary">Period: {s.startDate?.split('T')[0]} → {s.endDate?.split('T')[0]}</Typography>
                    <Typography variant="caption" color="text.secondary">Call: {Math.floor(s.callDurationSeconds / 60)}m</Typography>
                    <Typography variant="caption" color="text.secondary">Rest: {Math.floor(s.restDurationSeconds / 60)}m</Typography>
                    <Typography variant="caption" color="text.secondary">Calls: {s.totalCalls} ({s.totalCallMinutes}m total)</Typography>
                  </Box>
                  <Typography variant="caption" color="text.secondary" sx={{ display: 'block', mt: 1, fontSize: '0.7rem' }}>
                    Days: {s.activeDays} {s.dayStartTime && s.dayEndTime && `| Hours: ${s.dayStartTime} - ${s.dayEndTime}`} {s.nextCallAt && `| Next: ${new Date(s.nextCallAt).toLocaleString()}`}
                  </Typography>
                </Paper>
              ))}
            </Box>
          )}
        </Box>
      )}

      {activeTab === 3 && (
        <Box sx={{ maxWidth: 800 }}>
          <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 2, flexDirection: { xs: 'column', sm: 'row' }, gap: 1 }}>
            <Typography variant="h6" sx={{ fontWeight: 600, fontSize: { xs: '1rem', sm: '1.25rem' } }}>Call Recordings</Typography>
            <Typography variant="caption" color="text.secondary">{(recordings as any[]).length} recordings</Typography>
          </Box>
          {isRecordingsLoading ? (
            <Box sx={{ display: 'flex', justifyContent: 'center', alignItems: 'center', p: 4, border: '1px solid', borderColor: 'divider', borderRadius: 1 }}>
              <CircularProgress size={24} />
              <Typography variant="body2" sx={{ ml: 2, color: 'text.secondary' }}>Cargando grabaciones...</Typography>
            </Box>
          ) : (recordings as any[]).length === 0 ? (
            <Paper sx={{ p: 4, textAlign: 'center', border: '1px solid', borderColor: 'divider' }}>
              <Typography variant="body2" color="text.secondary">No recordings yet. Configure MixMonitor on Asterisk to enable automatic recording.</Typography>
            </Paper>
          ) : (
            <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
              {(recordings as any[]).map((rec: any) => (
                <Paper key={rec.id} sx={{ p: { xs: 2, sm: 2.5 }, border: '1px solid', borderColor: rec.status === 'Recording' ? 'success.main' : 'divider' }}>
                  <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 1, flexDirection: { xs: 'column', sm: 'row' }, gap: 1 }}>
                    <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, flexWrap: 'wrap' }}>
                      <Chip label={rec.status} size="small" color={rec.status === 'Completed' ? 'success' : rec.status === 'Recording' ? 'warning' : 'error'} sx={{ fontWeight: 600, fontSize: '0.7rem' }} />
                      <Typography variant="body2" sx={{ fontWeight: 600, fontSize: { xs: '0.8rem', sm: '0.875rem' } }}>{rec.phoneNumber}</Typography>
                      <Typography variant="caption" color="text.secondary">{rec.direction}</Typography>
                    </Box>
                    <Box sx={{ display: 'flex', gap: 1, alignItems: 'center' }}>
                      {rec.status === 'Completed' && <AudioPlayerWithControls src={api.getRecordingAudioUrl(rec.id)} />}
                      {rec.status === 'Completed' && (
                        <IconButton
                          size="small"
                          color="primary"
                          href={api.getRecordingDownloadUrl(rec.id)}
                          download
                          title={t('devices.recordingsDownload') || 'Download recording'}
                        >
                          <DownloadIcon fontSize="small" />
                        </IconButton>
                      )}
                      {canDelete && (
                        <IconButton
                          size="small"
                          color="error"
                          onClick={() => {
                            if (window.confirm('¿Está seguro de eliminar esta grabación?')) {
                              deleteRecordingMutation.mutate(rec.id);
                            }
                          }}
                          disabled={deleteRecordingMutation.isPending}
                        >
                          <DeleteIcon fontSize="small" />
                        </IconButton>
                      )}
                      {rec.maxBer !== undefined && rec.maxBer !== null && (
                        <Chip label={`Max BER: ${rec.maxBer}`} size="small" color={rec.maxBer === 0 ? 'success' : rec.maxBer < 5 ? 'warning' : 'error'} sx={{ fontWeight: 700, fontSize: '0.7rem' }} />
                      )}
                    </Box>
                  </Box>
                  <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr 1fr', sm: 'repeat(4, 1fr)' }, gap: 1, mt: 1 }}>
                    <Typography variant="caption" color="text.secondary">Date: {new Date(rec.startedAt).toLocaleString()}</Typography>
                    <Typography variant="caption" color="text.secondary">Duration: {rec.durationSeconds ? `${Math.floor(rec.durationSeconds / 60)}m ${rec.durationSeconds % 60}s` : '-'}</Typography>
                    <Typography variant="caption" color="text.secondary">Size: {rec.fileSizeBytes > 0 ? `${(rec.fileSizeBytes / 1024).toFixed(1)} KB` : '-'}</Typography>
                    <Typography variant="caption" color="text.secondary" sx={{ fontFamily: 'monospace' }}>Channel: {rec.asteriskChannel || '-'}</Typography>
                  </Box>
                </Paper>
              ))}
            </Box>
          )}
        </Box>
      )}

      <ConfirmModal open={confirmOpen} title={t("devices.delete")} content={`Are you sure you want to delete device "${device.deviceName}"? This action cannot be undone.`} confirmText={t("devices.delete")} cancelText={t("rules.cancel")} confirmColor="error" onConfirm={confirmDelete} onCancel={() => setConfirmOpen(false)} />
    </Box>
  );
}
