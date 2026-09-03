import React, { useState, useEffect, useRef, useCallback } from 'react';
import { useTranslation } from 'react-i18next';
import Softphone from '../components/Softphone';
import Dialpad from '../components/Dialpad';
import RadarMap from '../components/RadarMap';
import { useParams, useNavigate } from 'react-router-dom';
import { useDeviceDetails } from '../hooks/useDashboard';
import { useDeleteDevice, useGlobalActiveCall } from '../hooks/useDevices';
import { api } from '../api/client';
import { parseTimestamp } from '../api/client';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useAuth } from '../auth/AuthContext';
import { ConfirmModal } from '../components/ConfirmModal';
import { useWebRTC } from '../hooks/useWebRTC';
import { useAudioStream } from '../hooks/useAudioStream';
import ExecutionHistory from '../components/ExecutionHistory';
import { SessionState } from 'sip.js';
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
  Snackbar,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Tab,
  Tabs,
  Collapse,
  Slider,
} from '@mui/material';
import ArrowBackIcon from '@mui/icons-material/ArrowBack';
import EditIcon from '@mui/icons-material/Edit';
import DeleteIcon from '@mui/icons-material/Delete';
import DownloadIcon from '@mui/icons-material/Download';
import ExpandMoreIcon from '@mui/icons-material/ExpandMore';
import ExpandLessIcon from '@mui/icons-material/ExpandLess';
import PlayArrowIcon from '@mui/icons-material/PlayArrow';
import PauseIcon from '@mui/icons-material/Pause';
import VolumeUpIcon from '@mui/icons-material/VolumeUp';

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

function StatCard({ label, value, color, icon }: { label: string; value: number | string; color: string; icon?: string }) {
  return (
    <Paper
      elevation={0}
      sx={{
        p: { xs: 0.5, sm: 1 },
        textAlign: 'center',
        border: '1px solid',
        borderColor: `${color}30`,
        borderRadius: 1.5,
        background: `linear-gradient(135deg, ${color}08 0%, ${color}03 100%)`,
        transition: 'all 0.2s ease-in-out',
        cursor: 'pointer',
        minWidth: 0,
        overflow: 'hidden',
        '&:hover': {
          transform: 'translateY(-1px)',
          boxShadow: `0 4px 12px ${color}20`,
          borderColor: `${color}60`,
        },
      }}
    >
      {icon && <Typography sx={{ fontSize: { xs: '0.85rem', sm: '1rem' }, mb: 0 }}>{icon}</Typography>}
      <Typography variant="body1" sx={{ fontWeight: 800, color, fontSize: { xs: '1rem', sm: '1.1rem' }, lineHeight: 1.2 }}>{value}</Typography>
      <Typography variant="caption" color="text.secondary" sx={{ fontSize: { xs: '0.55rem', sm: '0.6rem' }, fontWeight: 500, textTransform: 'uppercase', letterSpacing: 0.3 }}>{label}</Typography>
    </Paper>
  );
}

function AudioPlayerWithControls({ src }: { src: string }) {
  const audioRef = useRef<HTMLAudioElement>(null);
  const [playing, setPlaying] = useState(false);
  const [currentTime, setCurrentTime] = useState(0);
  const [duration, setDuration] = useState(0);
  const [volume, setVolume] = useState(1);

  const togglePlay = () => {
    if (!audioRef.current) return;
    if (playing) { audioRef.current.pause(); } else { audioRef.current.play(); }
    setPlaying(!playing);
  };

  const handleSeek = (_: any, value: number | number[]) => {
    if (audioRef.current && typeof value === 'number') {
      audioRef.current.currentTime = value;
      setCurrentTime(value);
    }
  };

  const handleVolumeChange = (_: any, value: number | number[]) => {
    if (audioRef.current && typeof value === 'number') {
      audioRef.current.volume = value / 100;
      setVolume(value / 100);
    }
  };

  const formatTime = (sec: number) => {
    const m = Math.floor(sec / 60);
    const s = Math.floor(sec % 60);
    return `${m}:${s.toString().padStart(2, '0')}`;
  };

  useEffect(() => {
    const audio = audioRef.current;
    if (!audio) return;
    const onTime = () => setCurrentTime(audio.currentTime);
    const onDur = () => setDuration(audio.duration || 0);
    const onEnd = () => setPlaying(false);
    audio.addEventListener('timeupdate', onTime);
    audio.addEventListener('loadedmetadata', onDur);
    audio.addEventListener('ended', onEnd);
    return () => { audio.removeEventListener('timeupdate', onTime); audio.removeEventListener('loadedmetadata', onDur); audio.removeEventListener('ended', onEnd); };
  }, []);

  return (
    <Box sx={{ display: 'flex', flexDirection: 'column', gap: 0.5, p: { xs: 1, sm: 1.5 }, border: '1px solid', borderColor: 'divider', borderRadius: 2, background: 'rgba(0,0,0,0.02)' }}>
      <audio ref={audioRef} src={src} preload="none" style={{ display: 'none' }} />
      <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
        <IconButton onClick={togglePlay} size="small" sx={{ color: 'primary.main' }}>
          {playing ? <PauseIcon fontSize="small" /> : <PlayArrowIcon fontSize="small" />}
        </IconButton>
        <Typography variant="caption" sx={{ fontSize: '0.75rem', minWidth: 35, color: 'text.secondary' }}>{formatTime(currentTime)}</Typography>
        <Slider size="small" value={currentTime} max={duration || 100} onChange={handleSeek} sx={{ flex: 1, minWidth: 0, py: 0, '& .MuiSlider-thumb': { width: 12, height: 12 }, '& .MuiSlider-track': { height: 3 }, '& .MuiSlider-rail': { height: 3 } }} />
        <Typography variant="caption" sx={{ fontSize: '0.75rem', minWidth: 35, color: 'text.secondary' }}>{formatTime(duration)}</Typography>
        <Box sx={{ display: { xs: 'none', sm: 'flex' }, alignItems: 'center', gap: 0.5, ml: 1 }}>
          <VolumeUpIcon sx={{ fontSize: '1rem', color: 'text.secondary' }} />
          <Slider size="small" value={volume * 100} max={100} onChange={handleVolumeChange} sx={{ width: 60, py: 0, '& .MuiSlider-thumb': { width: 10, height: 10 }, '& .MuiSlider-track': { height: 2 }, '& .MuiSlider-rail': { height: 2 } }} />
        </Box>
      </Box>
    </Box>
  );
}

export default function DeviceDetailPage() {
  const { t } = useTranslation();
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const { hasPermission } = useAuth();
  const { data: globalActiveCall } = useGlobalActiveCall();
  const isInCallGlobal = !!globalActiveCall?.isActive;
  const telemetryRefetchMs = isInCallGlobal ? 3000 : 5000;
  const { data, isLoading, error } = useDeviceDetails(id || '', telemetryRefetchMs);
  const deleteDevice = useDeleteDevice();
  const queryClient = useQueryClient();
  const [activeTab, setActiveTab] = useState(0);
  const [phoneNumber, setPhoneNumber] = useState('');
  const canUpdate = hasPermission('device:update');
  const canCreateSchedule = hasPermission('workflow:create') || hasPermission('device:update');
  const canDelete = hasPermission('device:delete');



  const deleteRecordingMutation = useMutation({
    mutationFn: (recordingId: string) => api.deleteRecording(recordingId),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['recordings', id] });
    }
  });

  const batchDeleteMutation = useMutation({
    mutationFn: async (ids: string[]) => {
      for (const recId of ids) {
        await api.deleteRecording(recId);
      }
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['recordings', id] });
      setSelectedRecordings(new Set());
      setBatchDeleteMode(false);
    }
  });  const [confirmOpen, setConfirmOpen] = useState(false);
  const [confirmScheduleDelete, setConfirmScheduleDelete] = useState<string | null>(null);
  const [confirmRecordingDelete, setConfirmRecordingDelete] = useState<string | null>(null);
  const [batchDeleteMode, setBatchDeleteMode] = useState(false);
  const [selectedRecordings, setSelectedRecordings] = useState<Set<string>>(new Set());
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
      queryClient.invalidateQueries({ queryKey: ['devices', 'details', id] });
      queryClient.invalidateQueries({ queryKey: ['recordings', id] });
      if (variables.commandType === 'ATH') {
        // After hangup, batch invalidations at key intervals
        setTimeout(() => {
          queryClient.invalidateQueries({ queryKey: ['activeCall', id] });
          queryClient.invalidateQueries({ queryKey: ['devices', 'details', id] });
        }, 1500);
        setTimeout(() => {
          queryClient.invalidateQueries({ queryKey: ['activeCall', id] });
          queryClient.invalidateQueries({ queryKey: ['recordings', id] });
          queryClient.invalidateQueries({ queryKey: ['devices', 'details', id] });
        }, 5000);
      } else {
        setTimeout(() => queryClient.invalidateQueries({ queryKey: ['devices', 'details', id] }), 2000);
      }
    },
    onError: (err: any, variables) => {
      // If ATD command fails, reset optimistic call state and show error
      if (variables.commandType === 'ATD') {
        setAmiCallActive(false);
        setCallError(err?.message || 'Call failed. Please try again.');
      }
      if (variables.commandType === 'ATH') {
        // ATH failure is less critical, just log
        console.error('Hangup failed:', err);
      }
    },
  });

  const { data: schedules = [] } = useQuery({ queryKey: ['schedules', id], queryFn: () => api.getSchedules(id || ''), enabled: !!id });
  const { data: recordings = [], isLoading: isRecordingsLoading } = useQuery({
    queryKey: ['recordings', id],
    queryFn: () => api.getRecordings(id || ''),
    enabled: !!id,
    refetchInterval: 10000, // Refetch every 10s to catch recording finalization quickly
  });

  const [showScheduleForm, setShowScheduleForm] = useState(false);
  const [expandedSchedule, setExpandedSchedule] = useState<string | null>(null);
  const [recordingsPage, setRecordingsPage] = useState(0);
  const [dateFilter, setDateFilter] = useState<'all' | 'today' | '7days' | '30days' | 'custom'>('all');
  const [customStartDate, setCustomStartDate] = useState('');
  const [customEndDate, setCustomEndDate] = useState('');
  const [timeFilter, setTimeFilter] = useState<'all' | 'morning' | 'afternoon' | 'night' | 'dawn'>('all');
  const [directionFilter, setDirectionFilter] = useState<'all' | 'Inbound' | 'Outbound'>('all');
  const [statusFilter, setStatusFilter] = useState<'all' | 'Completed' | 'Recording' | 'Failed'>('all');
  const [callerFilter, setCallerFilter] = useState<'all' | 'webrtc' | 'schedule' | 'external'>('all');
  const [filtersExpanded, setFiltersExpanded] = useState(false);
  const RECORDINGS_PER_PAGE = 15;
  const allRecordings = recordings as any[];
  const filteredRecordings = allRecordings.filter((rec: any) => {
    // Date filter
    if (dateFilter !== 'all') {
      const recDate = new Date(rec.startedAt + (rec.startedAt.includes('Z') ? '' : 'Z'));
      const now = new Date();
      if (dateFilter === 'today') {
        if (recDate.toDateString() !== now.toDateString()) return false;
      } else if (dateFilter === '7days') {
        if (recDate < new Date(now.getTime() - 7 * 24 * 60 * 60 * 1000)) return false;
      } else if (dateFilter === '30days') {
        if (recDate < new Date(now.getTime() - 30 * 24 * 60 * 60 * 1000)) return false;
      } else if (dateFilter === 'custom' && customStartDate && customEndDate) {
        const start = new Date(customStartDate);
        const end = new Date(customEndDate);
        end.setHours(23, 59, 59);
        if (recDate < start || recDate > end) return false;
      }
    }
    // Time filter
    if (timeFilter !== 'all') {
      const recDate = new Date(rec.startedAt + (rec.startedAt.includes('Z') ? '' : 'Z'));
      const hour = recDate.getHours();
      if (timeFilter === 'morning' && (hour < 6 || hour >= 12)) return false;
      if (timeFilter === 'afternoon' && (hour < 12 || hour >= 18)) return false;
      if (timeFilter === 'night' && (hour < 18 || hour >= 24)) return false;
      if (timeFilter === 'dawn' && (hour < 0 || hour >= 6)) return false;
    }
    // Direction filter
    if (directionFilter !== 'all' && rec.direction !== directionFilter) return false;
    // Status filter
    if (statusFilter !== 'all' && rec.status !== statusFilter) return false;
    // Caller filter
    if (callerFilter !== 'all') {
      const info = (rec.callerInfo || '').toLowerCase();
      if (callerFilter === 'webrtc' && !info.startsWith('webrtc')) return false;
      if (callerFilter === 'schedule' && !info.startsWith('schedule')) return false;
      if (callerFilter === 'external' && info !== 'external' && info !== '') return false;
      if (callerFilter === 'external' && info === '') return false;
    }
    return true;
  });
  const recordingsTotalPages = Math.ceil(filteredRecordings.length / RECORDINGS_PER_PAGE);
  const pagedRecordings = filteredRecordings.slice(recordingsPage * RECORDINGS_PER_PAGE, (recordingsPage + 1) * RECORDINGS_PER_PAGE);
  const [scheduleForm, setScheduleForm] = useState<{
    name: string; phoneNumber: string; startDate: string; endDate: string;
    callDurationSeconds: number | string; restDurationSeconds: number | string;
    activeDays: string[]; dayStartTime: string; dayEndTime: string;
  }>({
    name: 'Free Inmarsat 24h', phoneNumber: '+870776999999',
    startDate: new Date().toISOString().split('T')[0], endDate: new Date(Date.now() + 86400000).toISOString().split('T')[0],
    callDurationSeconds: 300, restDurationSeconds: 300,
    activeDays: ['Mon','Tue','Wed','Thu','Fri','Sat','Sun'], dayStartTime: '', dayEndTime: '',
  });

  const createScheduleMutation = useMutation({
    mutationFn: () => {
      const userTimezone = Intl.DateTimeFormat().resolvedOptions().timeZone;
      return api.createSchedule({
        deviceId: id || '', phoneNumber: scheduleForm.phoneNumber, name: scheduleForm.name, isEnabled: true,
        startDate: scheduleForm.startDate, endDate: scheduleForm.endDate,
        callDurationSeconds: typeof scheduleForm.callDurationSeconds === 'string' ? Math.max(0, parseInt(scheduleForm.callDurationSeconds) || 0) : scheduleForm.callDurationSeconds,
        restDurationSeconds: Math.max(10, typeof scheduleForm.restDurationSeconds === 'string' ? parseInt(scheduleForm.restDurationSeconds) || 300 : scheduleForm.restDurationSeconds),
        activeDays: scheduleForm.activeDays.join(','), dayStartTime: scheduleForm.dayStartTime || null, dayEndTime: scheduleForm.dayEndTime || null,
        timezone: userTimezone,
      });
    },
    onSuccess: () => { queryClient.invalidateQueries({ queryKey: ['schedules', id] }); setShowScheduleForm(false); setEditingSchedule(null); setScheduleError(null); },
    onError: (err: any) => { console.error('[Schedule] Create failed:', err); setScheduleError(err?.message || 'Failed to create schedule'); },
  });

  const [editingSchedule, setEditingSchedule] = useState<any>(null);
  const [editForm, setEditForm] = useState<{
    name: string; phoneNumber: string; callDurationSeconds: number | string; restDurationSeconds: number | string;
    activeDays: string[]; dayStartTime: string; dayEndTime: string; startDate: string; endDate: string;
  }>({
    name: '', phoneNumber: '', callDurationSeconds: 300, restDurationSeconds: 300,
    activeDays: ['Mon','Tue','Wed','Thu','Fri','Sat','Sun'], dayStartTime: '', dayEndTime: '', startDate: '', endDate: '',
  });

  const updateScheduleMutation = useMutation({
    mutationFn: (scheduleId: string) => {
      const userTimezone = Intl.DateTimeFormat().resolvedOptions().timeZone;
      return api.updateSchedule(scheduleId, {
        phoneNumber: editForm.phoneNumber, name: editForm.name, isEnabled: editingSchedule?.isEnabled ?? true,
        startDate: editForm.startDate ? new Date(editForm.startDate).toISOString() : editingSchedule?.startDate || new Date().toISOString(),
        endDate: editForm.endDate ? new Date(editForm.endDate).toISOString() : editingSchedule?.endDate || new Date().toISOString(),
        callDurationSeconds: typeof editForm.callDurationSeconds === 'string' ? Math.max(0, parseInt(editForm.callDurationSeconds) || 0) : editForm.callDurationSeconds,
        restDurationSeconds: Math.max(10, typeof editForm.restDurationSeconds === 'string' ? parseInt(editForm.restDurationSeconds) || 300 : editForm.restDurationSeconds),
        activeDays: editForm.activeDays.join(','), dayStartTime: editForm.dayStartTime || null, dayEndTime: editForm.dayEndTime || null,
        timezone: userTimezone,
      });
    },
    onSuccess: () => { queryClient.invalidateQueries({ queryKey: ['schedules', id] }); setEditingSchedule(null); setScheduleError(null); },
    onError: (err: any) => { console.error('[Schedule] Update failed:', err); setScheduleError(err?.message || 'Failed to update schedule'); },
  });

  const toggleScheduleMutation = useMutation({ mutationFn: (scheduleId: string) => api.toggleSchedule(scheduleId), onSuccess: () => queryClient.invalidateQueries({ queryKey: ['schedules', id] }) });
  const deleteScheduleMutation = useMutation({ mutationFn: (scheduleId: string) => api.deleteSchedule(scheduleId), onSuccess: () => queryClient.invalidateQueries({ queryKey: ['schedules', id] }) });

  const [callDuration, setCallDuration] = useState(0);
  const [amiCallActive, setAmiCallActive] = useState(false);
  const [currentPhoneNumber, setCurrentPhoneNumber] = useState<string>('');
  const [recentHangup, setRecentHangup] = useState(false);
  const [callError, setCallError] = useState<string | null>(null);
  const [scheduleError, setScheduleError] = useState<string | null>(null);
  const callStartedAtRef = useRef<number | null>(null);

  const { data: activeCall } = useQuery({ queryKey: ['activeCall', id], queryFn: () => api.getActiveCall(id || ''), refetchInterval: 1000, enabled: !!id });

  const { user } = useAuth();
  const webrtc = useWebRTC({
    wssServer: `${window.location.protocol === 'https:' ? 'wss' : 'ws'}://${window.location.host}/ws/sip`,
    uri: 'sip:555@192.168.10.15',
    authorizationUsername: '555',
    authorizationPassword: 'webrtc_secure_555',
    displayName: user?.displayName || user?.email,
  });

  const audioStream = useAudioStream({});

  const toggleListen = useCallback(() => {
    const channel = activeCall?.channel;
    if (!channel) return;
    if (audioStream.status === 'streaming') {
      audioStream.disconnect();
    } else {
      audioStream.connect(channel);
    }
  }, [activeCall?.channel, audioStream.status]);

  const { data: gpsData } = useQuery({
    queryKey: ['gps', id],
    queryFn: () => fetch(`/api/devices/${id}/gps`, { headers: { Authorization: `Bearer ${localStorage.getItem('etop_token')}` } }).then(r => r.json()),
    refetchInterval: 30000,
    enabled: !!id,
  });

  const { device, recentTelemetry, recentCommands, activeIncidents, stats } = data ?? ({} as any);
  const callActive = recentTelemetry?.find((t: any) => t.streamName === 'call-status' && t.metricName === 'call-active');
  
  // Use WebRTC session state for UI logic as primary if WebRTC is registered
  const isInCall = webrtc.sessionState === 'Established' || amiCallActive || (callActive && callActive.value === 1);

  const devicesWithLoc = device ? [device].map((d: any) => {
    if (gpsData?.available && gpsData.latitude != null && gpsData.longitude != null) {
      const lat = Number(gpsData.latitude);
      const lng = Number(gpsData.longitude);
      if (!isNaN(lat) && !isNaN(lng) && lat !== 0 && lng !== 0) {
        return { ...d, lat, lng };
      }
    }
    if (d.deviceLocation) {
      try {
        const parts = d.deviceLocation.split(',').map((p:string) => p.trim().split(':')[1]);
        if (parts.length === 2) {
          const lat = parseFloat(parts[0]);
          const lng = parseFloat(parts[1]);
          if (!isNaN(lat) && !isNaN(lng)) {
            return { ...d, lat, lng };
          }
        }
      } catch (e) {}
    }
    return { ...d, lat: null, lng: null };
  }) : [];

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

  // Reset call state when WebRTC session terminates (e.g., after hangup or error)
  useEffect(() => {
    if (webrtc.sessionState === SessionState.Terminated) {
      setAmiCallActive(false);
      callStartedAtRef.current = null;
      setCurrentPhoneNumber('');
    }
  }, [webrtc.sessionState]);

  // Auto-refresh device info (IMEI, IMSI, etc.) when entering device page
  useEffect(() => {
    if (id && device && !device.phoneImei) {
      const token = localStorage.getItem('etop_token');
      if (token) {
        fetch(`/api/devices/${id}/refresh-info`, {
          method: 'POST',
          headers: { Authorization: `Bearer ${token}`, 'Content-Type': 'application/json' }
        }).then(() => {
          queryClient.invalidateQueries({ queryKey: ['devices', 'details', id] });
        }).catch(() => {});
      }
    }
  }, [id, device?.phoneImei]);

  const formatDuration = (seconds: number) => {
    const m = Math.floor(seconds / 60); const s = seconds % 60;
    return `${m.toString().padStart(2, '0')}:${s.toString().padStart(2, '0')}`;
  };

  if (isLoading) return <Box sx={{ p: 3, color: 'text.secondary' }}>{t('deviceDetail.loading')}</Box>;
  if (error) return <Box sx={{ p: 3, color: 'error.main' }}>{t('deviceDetail.errorLoading')}</Box>;
  if (!data) return <Box sx={{ p: 3, color: 'text.secondary' }}>{t('deviceDetail.notFound')}</Box>;

  return (
      <Box sx={{ px: { xs: 0.5, sm: 2 } }}>
      {/* Header */}
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: { xs: 'center', sm: 'center' }, mb: 2, flexDirection: { xs: 'row', sm: 'row' }, gap: 1 }}>
        <Box sx={{ display: 'flex', alignItems: 'center', gap: 1.5, minWidth: 0 }}>
          <IconButton onClick={() => navigate('/devices')} size="small" sx={{ border: '1px solid', borderColor: 'divider', borderRadius: 2, flexShrink: 0 }}>
            <ArrowBackIcon fontSize="small" />
          </IconButton>
          <Box sx={{ minWidth: 0 }}>
            <Typography variant="h6" sx={{ fontWeight: 700, fontSize: { xs: '0.95rem', sm: '1.25rem' }, whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis' }}>{device.deviceName}</Typography>
            <Box sx={{ display: 'flex', gap: 0.5, alignItems: 'center' }}>
              <Chip label={device.status} size="small" color={statusColors[device.status] || 'default'} sx={{ fontWeight: 600, fontSize: '0.6rem', height: 20 }} />
              <Typography variant="caption" color="text.secondary" sx={{ fontSize: '0.6rem' }}>{device.serialNumber}</Typography>
            </Box>
          </Box>
        </Box>
        <Box sx={{ display: 'flex', gap: 0.5, alignItems: 'center', flexShrink: 0 }}>
          {rssi && (
            <Chip
              label={`RSSI ${rssi.value}`}
              size="small"
              sx={{
                fontWeight: 700,
                fontSize: '0.7rem',
                height: 28,
                color: (rssi.value ?? 0) >= 20 ? 'success.main' : (rssi.value ?? 0) >= 10 ? 'warning.main' : 'error.main',
                border: '1px solid',
                borderColor: 'divider',
                background: 'action.hover',
              }}
            />
          )}
          {ber !== undefined && (
            <Chip
              label={`BER ${ber.value}`}
              size="small"
              sx={{
                fontWeight: 700,
                fontSize: '0.7rem',
                height: 28,
                color: ber.value === 0 ? 'success.main' : 'warning.main',
                border: '1px solid',
                borderColor: 'divider',
                background: 'action.hover',
              }}
            />
          )}
          <Button variant="outlined" size="small" startIcon={<EditIcon />} onClick={() => navigate(`/devices/${id}/edit`)} sx={{ fontSize: '0.7rem', py: 0.5, borderRadius: 2, borderColor: 'divider', display: { xs: 'none', sm: 'flex' } }}>{t('device.edit')}</Button>
          {canDelete && <Button variant="outlined" size="small" color="error" startIcon={<DeleteIcon />} onClick={() => setConfirmOpen(true)} sx={{ fontSize: '0.7rem', py: 0.5, borderRadius: 2, display: { xs: 'none', sm: 'flex' } }}>Delete</Button>}
          {/* Mobile: overflow menu */}
          <IconButton size="small" sx={{ border: '1px solid', borderColor: 'divider', borderRadius: 2, display: { xs: 'flex', sm: 'none' } }}
            onClick={(e) => { e.currentTarget.setAttribute('aria-controls', 'device-menu'); e.currentTarget.setAttribute('aria-expanded', 'true'); }}>
            <Typography sx={{ fontSize: '1.2rem', lineHeight: 1 }}>⋮</Typography>
          </IconButton>
        </Box>
      </Box>

      <Snackbar open={!!webrtc.error} autoHideDuration={6000} onClose={webrtc.clearError} anchorOrigin={{ vertical: 'top', horizontal: 'center' }}>
        <Alert onClose={webrtc.clearError} severity="error" sx={{ width: '100%', borderRadius: 2 }}>
          {webrtc.error}
        </Alert>
      </Snackbar>
      <Snackbar open={!!callError} autoHideDuration={6000} onClose={() => setCallError(null)} anchorOrigin={{ vertical: 'top', horizontal: 'center' }}>
        <Alert onClose={() => setCallError(null)} severity="error" sx={{ width: '100%', borderRadius: 2 }}>
          {callError}
        </Alert>
      </Snackbar>

      {/* Main Content: Dialpad + KPIs in a row on desktop, stacked on mobile */}
      <Box sx={{ display: 'flex', flexDirection: { xs: 'column', lg: 'row' }, gap: { xs: 1.5, lg: 2 }, mb: 1.5, alignItems: { lg: 'stretch' }, flex: 1 }}>

        {/* Left: Dialpad */}
        <Box sx={{ order: { xs: 2, lg: 1 }, flex: { lg: '0 0 240px', xl: '0 0 280px' } }}>
          <Dialpad
            phoneNumber={phoneNumber}
            setPhoneNumber={setPhoneNumber}
            isInCall={isInCall}
            callDuration={callDuration}
            currentPhoneNumber={currentPhoneNumber}
            onDial={() => { 
              setCallError(null);
              const cleanNumber = phoneNumber.replace(/[^0-9+]/g, '');
              if (!cleanNumber) return; // Guard: don't dial empty number
              setAmiCallActive(true); // Show "In Call" immediately
              if (webrtc.isRegistered) {
                const sipNumber = cleanNumber.startsWith('+') ? '00' + cleanNumber.substring(1) : cleanNumber;
                webrtc.call(`sip:9${sipNumber}@192.168.10.15`);
              } else {
                sendCommandMutation.mutate({ commandType: 'ATD', parameters: { number: cleanNumber } });
              }
            }}
            onHangup={() => { 
              if (webrtc.sessionState === 'Established') {
                // Send SIP BYE to hang up the call
                webrtc.hangup();
                // Also notify backend to ensure AMI state is cleaned up
                // (the SIP BYE should trigger AMI Hangup, but we ensure cleanup)
                setRecentHangup(true);
                sendCommandMutation.mutate({ commandType: 'ATH' }, { onSettled: () => setTimeout(() => setRecentHangup(false), 20000) });
              } else {
                setRecentHangup(true); 
                sendCommandMutation.mutate({ commandType: 'ATH' }, { onSettled: () => setTimeout(() => setRecentHangup(false), 20000) }); 
              }
            }}
            isPending={sendCommandMutation.isPending || webrtc.sessionState === 'Establishing'}
            pendingCommand={sendCommandMutation.variables?.commandType}
            formatDuration={formatDuration}
          />
          <Box sx={{ mt: 0.5 }}>
            <Softphone 
              isRegistered={webrtc.isRegistered}
              isInCall={isInCall} 
              isMuted={webrtc.isMuted}
              toggleMute={webrtc.toggleMute}
              remoteAudioRef={webrtc.remoteAudioRef}
              activeChannel={activeCall?.channel ?? undefined}
              isListening={audioStream.status === 'streaming'}
              onToggleListen={toggleListen}
            />
          </Box>
        </Box>

        {/* Right: KPIs + Map (desktop) - fills remaining space */}
        <Box sx={{ order: { xs: 1, lg: 2 }, flex: 1, display: 'flex', flexDirection: 'column', gap: { xs: 1, sm: 1.5 }, minWidth: 0 }}>
          <Box sx={{ display: 'grid', gridTemplateColumns: { xs: 'repeat(5, 1fr)', sm: 'repeat(3, 1fr)', md: 'repeat(5, 1fr)' }, gap: { xs: 0.5, sm: 1.5 } }}>
            <StatCard label={t('stats.total')} value={stats.totalCommands} color="#60a5fa" icon="📊" />
            <StatCard label={t('stats.last24h')} value={stats.commandsLast24h} color="#a78bfa" icon="⏱️" />
            <StatCard label={t('stats.ok')} value={stats.successfulCommands} color="#22c55e" icon="✅" />
            <StatCard label={t('stats.fail')} value={stats.failedCommands} color="#ef4444" icon="❌" />
            <StatCard label={t('stats.alerts')} value={stats.activeIncidents} color="#f97316" icon="⚠️" />
          </Box>
          <Box sx={{ flex: 1, minHeight: { lg: 200, xl: 250 }, display: { xs: 'none', lg: 'block' } }}>
            <RadarMap devices={devicesWithLoc} activeCall={activeCall} height="100%" zoom={12} deviceTelemetry={{ rssi: rssi?.value, ber: ber?.value }} />
          </Box>
        </Box>
      </Box>

      {/* Tabs */}
      <Box sx={{ mb: 1.5, borderBottom: '1px solid', borderColor: 'divider' }}>
        <Tabs
          value={activeTab}
          onChange={(_, v) => setActiveTab(v)}
          variant="scrollable"
          scrollButtons="auto"
          sx={{
            minHeight: 44,
            '& .MuiTab-root': {
              minHeight: 44,
              textTransform: 'none',
              fontWeight: 500,
              fontSize: { xs: '0.8rem', sm: '0.875rem' },
              borderRadius: '12px 12px 0 0',
              transition: 'all 0.2s ease',
              '&:hover': { backgroundColor: 'rgba(255,255,255,0.05)' },
            },
            '& .Mui-selected': {
              color: 'primary.main',
              fontWeight: 700,
            },
          }}
        >
          <Tab label={t('device.overview')} />
          <Tab label={t('device.commands')} />
          <Tab label={t('device.schedule')} />
          <Tab label={t('device.recordings')} />
        </Tabs>
      </Box>

      {/* Tab content - keep all mounted, show/hide with CSS */}
      <Box sx={{ display: activeTab === 0 ? 'block' : 'none' }}>
        <>
          {/* Row 1: Device Info + Recent Commands */}
          <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', md: '1fr 1fr' }, gap: { xs: 1.5, sm: 2.5 }, mb: 2, alignItems: 'start' }}>
            <Paper elevation={0} sx={{ p: { xs: 1.5, sm: 2 }, border: '1px solid', borderColor: 'divider', borderRadius: 3, background: 'background.paper', alignSelf: 'start' }}>
              <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: { xs: 1, sm: 1.5 } }}>
                <Typography variant="h6" sx={{ fontWeight: 600, fontSize: { xs: '0.85rem', sm: '1.05rem' }, display: 'flex', alignItems: 'center', gap: 1 }}>
                  📋 {t('device.information')}
                </Typography>
                {(canUpdate || canCreateSchedule) && (
                  <Button size="small" variant="outlined" onClick={async () => {
                    const token = localStorage.getItem('etop_token');
                    const headers = { 'Authorization': 'Bearer ' + token, 'Content-Type': 'application/json' };
                    const cmds: Record<string, string> = {};
                    for (const cmd of ['AT+CGSN', 'AT+CIMI', 'AT+GSN', 'AT+CGMI', 'AT+CGMM', 'AT+COPS?']) {
                      try {
                        const r = await fetch('/api/devices/' + id + '/commands', { method: 'POST', headers, body: JSON.stringify({ commandType: cmd }) });
                        const d = await r.json();
                        cmds[cmd] = (d.output || '').trim();
                      } catch { cmds[cmd] = ''; }
                      await new Promise(r => setTimeout(r, 500));
                    }
                    const imei = cmds['AT+CGSN'] || '';
                    const imsi = (cmds['AT+CIMI'] || '').replace('+CIMI:', '').replace(/"/g, '').trim();
                    const manufacturer = cmds['AT+CGMI'] || '';
                    const model = cmds['AT+CGMM'] || '';
                    const ops = cmds['AT+COPS?'] || '';
                    const opMatch = ops.match(/"(\d+)"/);
                    const operator_ = opMatch ? opMatch[1] : '';
                    // Save to device via refresh-info endpoint (will handle DB save)
                    await fetch('/api/devices/' + id + '/refresh-info', { method: 'POST', headers });
      queryClient.invalidateQueries({ queryKey: ['devices', 'details', id] });
                  }} sx={{ fontSize: '0.7rem' }}>
                    {t('deviceDetail.refreshInfo')}
                  </Button>
                )}
              </Box>
              <InfoRow label={t('deviceDetail.deviceName')} value={device.deviceName} />
              <InfoRow label={t('deviceDetail.serialNumber')} value={device.serialNumber} />
              <InfoRow label={t('deviceDetail.model')} value={device.model} />
              <InfoRow label={t('deviceDetail.manufacturer')} value={device.manufacturer} />
              <InfoRow label={t('deviceDetail.firmwareVersion')} value={device.firmwareVersion} />
              <InfoRow label={t('deviceDetail.deviceType')} value={device.deviceTypeId} />
              <InfoRow label={t('deviceDetail.description')} value={device.description} />
              <InfoRow label={t('deviceDetail.location')} value={device.deviceLocation} />
              <InfoRow label={t('deviceDetail.adapter')} value={device.adapterId} />
              <InfoRow label="Last Seen" value={device.lastSeenAt ? parseTimestamp(device.lastSeenAt).toLocaleString() : null} />
              <InfoRow label="Created At" value={parseTimestamp(device.createdAt).toLocaleString()} />
              {/* Auto-detected device identity */}
              {device.phoneImei &&               <InfoRow label={t('deviceDetail.imei')} value={device.phoneImei} />}
              {device.phoneImsi && <InfoRow label={t('deviceDetail.imsi')} value={device.phoneImsi} />}
              {device.networkOperator && <InfoRow label={t('deviceDetail.network')} value={device.networkOperator} />}
              {device.deviceModel && <InfoRow label={t('deviceDetail.phoneModel')} value={device.deviceModel} />}
              {device.deviceManufacturer && <InfoRow label={t('deviceDetail.phoneManufacturer')} value={device.deviceManufacturer} />}
            </Paper>
            <Paper elevation={0} sx={{ p: { xs: 1.5, sm: 2 }, border: '1px solid', borderColor: 'divider', borderRadius: 3, background: 'background.paper', alignSelf: 'start' }}>
              <Typography variant="h6" sx={{ mb: { xs: 1, sm: 1.5 }, fontWeight: 600, fontSize: { xs: '0.85rem', sm: '1.05rem' }, display: 'flex', alignItems: 'center', gap: 1 }}>
                📨 {t('deviceDetail.recentCommands')}
              </Typography>
              {recentCommands.length === 0 ? (
                <Typography variant="body2" color="text.secondary" sx={{ textAlign: 'center', py: 2 }}>{t('deviceDetail.noCommands')}</Typography>
              ) : (
                <Box sx={{ maxHeight: 500, overflowY: 'auto' }}>
                  {recentCommands.map((cmd: any) => (
                    <Box key={cmd.id} sx={{ py: 1, borderBottom: '1px solid', borderColor: 'divider' }}>
                      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                        <Typography variant="body2" sx={{ fontWeight: 500, fontSize: { xs: '0.78rem', sm: '0.875rem' } }}>{cmd.commandType}</Typography>
                        <Chip label={cmd.status} size="small" color={commandStatusColors[cmd.status] || 'default'} sx={{ fontSize: { xs: '0.6rem', sm: '0.7rem' } }} />
                      </Box>
                      <Typography variant="caption" color="text.secondary" sx={{ fontSize: { xs: '0.65rem', sm: '0.75rem' } }}>
                        {parseTimestamp(cmd.sentAt).toLocaleString()} {cmd.executionTime && `(${(cmd.executionTime.totalSeconds || 0).toFixed(1)}s)`}
                      </Typography>
                      {cmd.errorMessage && <Typography variant="caption" color="error.main" sx={{ display: 'block', fontSize: { xs: '0.65rem', sm: '0.75rem' } }}>{cmd.errorMessage}</Typography>}
                    </Box>
                  ))}
                </Box>
              )}
            </Paper>
          </Box>

          {/* Row 2: Telemetry (full width) */}
          <Paper elevation={0} sx={{ p: { xs: 1.5, sm: 2 }, border: '1px solid', borderColor: 'divider', borderRadius: 3, background: 'background.paper', mb: 2 }}>
            <Typography variant="h6" sx={{ mb: { xs: 1, sm: 1.5 }, fontWeight: 600, fontSize: { xs: '0.85rem', sm: '1.05rem' }, display: 'flex', alignItems: 'center', gap: 1 }}>
              📡 {t('deviceDetail.recentTelemetry')}
            </Typography>
            {recentTelemetry.length === 0 ? (
              <Typography variant="body2" color="text.secondary" sx={{ textAlign: 'center', py: 2 }}>{t('deviceDetail.noTelemetry')}</Typography>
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
                          <TableCell sx={{ fontSize: { xs: '0.72rem', sm: '0.8rem' } }}>{t.streamName}</TableCell>
                          <TableCell sx={{ fontSize: { xs: '0.72rem', sm: '0.8rem' }, display: { xs: 'none', sm: 'table-cell' } }}>{t.metricName}</TableCell>
                          <TableCell align="right" sx={{ color: 'primary.main', fontWeight: 600, fontSize: { xs: '0.72rem', sm: '0.8rem' } }}>{t.value != null ? t.value.toFixed(1) : '-'} {t.unit}</TableCell>
                          <TableCell align="right" sx={{ color: 'text.secondary', fontSize: { xs: '0.65rem', sm: '0.75rem' }, display: { xs: 'none', md: 'table-cell' } }}>{new Date(t.timestamp + (t.timestamp.includes('Z') ? '' : 'Z')).toLocaleTimeString()}</TableCell>
                        </TableRow>
                      ))}
                    </TableBody>
                  </Table>
                </TableContainer>
              </Box>
            )}
          </Paper>

          {/* Row 3: Active Incidents (full width) */}
          {activeIncidents.length > 0 && (
            <Paper elevation={0} sx={{ p: { xs: 1.5, sm: 2 }, border: '1px solid', borderColor: 'divider', borderRadius: 3, background: 'background.paper' }}>
              <Typography variant="h6" sx={{ mb: { xs: 1, sm: 1.5 }, fontWeight: 600, fontSize: { xs: '0.85rem', sm: '1.05rem' }, display: 'flex', alignItems: 'center', gap: 1 }}>
                🔔 {t('deviceDetail.activeIncidents')}
              </Typography>
              <Box sx={{ maxHeight: 200, overflowY: 'auto' }}>
                {activeIncidents.map((inc: any) => (
                  <Box key={inc.id} sx={{ py: 1, borderBottom: '1px solid', borderColor: 'divider' }}>
                    <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                      <Typography variant="body2" sx={{ fontWeight: 500, fontSize: { xs: '0.78rem', sm: '0.875rem' } }}>{inc.title}</Typography>
                      <Chip label={inc.severity} size="small" color={severityColors[inc.severity] || 'default'} sx={{ fontSize: { xs: '0.6rem', sm: '0.7rem' } }} />
                    </Box>
                    <Typography variant="caption" color="text.secondary" sx={{ fontSize: { xs: '0.65rem', sm: '0.75rem' } }}>{inc.description}</Typography>
                    <Typography variant="caption" color="text.secondary" sx={{ display: 'block', fontSize: { xs: '0.6rem', sm: '0.7rem' } }}>{new Date(inc.createdAt + (inc.createdAt.includes('Z') ? '' : 'Z')).toLocaleString()}</Typography>
                  </Box>
                ))}
              </Box>
            </Paper>
          )}
        </>
      </Box>

      <Box sx={{ display: activeTab === 1 ? 'block' : 'none' }}>
        <TerminalCommandsTab deviceId={id || ''} canExecute={canCommand} />
      </Box>

      <Box sx={{ display: activeTab === 2 ? 'block' : 'none' }}>
        <Box sx={{ width: '100%' }}>
          <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 2, flexDirection: { xs: 'column', sm: 'row' }, gap: 1 }}>
            <Typography variant="h6" sx={{ fontWeight: 600, fontSize: { xs: '0.95rem', sm: '1.1rem' }, display: 'flex', alignItems: 'center', gap: 1 }}>
              📅 {t('deviceDetail.scheduledCalls')}
            </Typography>
            {canCreateSchedule && <Button variant="contained" size="small" onClick={() => setShowScheduleForm(!showScheduleForm)} sx={{ borderRadius: 2 }}>{showScheduleForm ? t('deviceDetail.cancel') : t('deviceDetail.newSchedule')}</Button>}
          </Box>
          {showScheduleForm && (
            <Paper elevation={0} sx={{ p: { xs: 2, sm: 2.5 }, border: '1px solid', borderColor: 'divider', borderRadius: 3, background: 'background.paper', mb: 2 }}>
              <Typography variant="h6" sx={{ mb: 2, fontWeight: 600, fontSize: { xs: '0.95rem', sm: '1.1rem' }, display: 'flex', alignItems: 'center', gap: 1 }}>
                📅 Scheduled Calls
              </Typography>
              {scheduleError && (
                <Alert severity="warning" sx={{ mb: 2 }} onClose={() => setScheduleError(null)}>
                  {scheduleError}
                </Alert>
              )}
              <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', sm: '1fr 1fr' }, gap: 2, mb: 2 }}>
                <TextField label="Name" size="small" value={scheduleForm.name} onChange={e => setScheduleForm(p => ({...p, name: e.target.value}))} />
                <TextField label="Phone Number" size="small" value={scheduleForm.phoneNumber} onChange={e => setScheduleForm(p => ({...p, phoneNumber: e.target.value}))} />
                <TextField label="Start Date" type="date" size="small" slotProps={{ inputLabel: { shrink: true } }} value={scheduleForm.startDate} onChange={e => setScheduleForm(p => ({...p, startDate: e.target.value}))} />
                <TextField label="End Date" type="date" size="small" slotProps={{ inputLabel: { shrink: true } }} value={scheduleForm.endDate} onChange={e => setScheduleForm(p => ({...p, endDate: e.target.value}))} />
                <TextField label="Call Duration (s)" type="number" size="small" value={String(scheduleForm.callDurationSeconds)} onChange={e => { const v = e.target.value; setScheduleForm(p => ({...p, callDurationSeconds: v === '' ? '' : parseInt(v) || ''})); }} />
                <TextField label="Rest Duration (s)" type="number" size="small" value={String(scheduleForm.restDurationSeconds)} onChange={e => { const v = e.target.value; setScheduleForm(p => ({...p, restDurationSeconds: v === '' ? '' : parseInt(v) || ''})); }} />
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
          {editingSchedule && (
            <Paper elevation={0} sx={{ p: { xs: 2, sm: 2.5 }, border: '1px solid', borderColor: 'primary.main', borderRadius: 3, background: 'background.paper', mb: 2 }}>
              <Typography variant="h6" sx={{ mb: 2, fontWeight: 600, fontSize: { xs: '0.95rem', sm: '1.1rem' } }}>
                ✏️ Edit Schedule
              </Typography>
              {scheduleError && (
                <Alert severity="warning" sx={{ mb: 2 }} onClose={() => setScheduleError(null)}>
                  {scheduleError}
                </Alert>
              )}
              <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', sm: '1fr 1fr' }, gap: 2, mb: 2 }}>
                <TextField label="Name" size="small" value={editForm.name} onChange={e => setEditForm(p => ({...p, name: e.target.value}))} />
                <TextField label="Phone Number" size="small" value={editForm.phoneNumber} onChange={e => setEditForm(p => ({...p, phoneNumber: e.target.value}))} />
                <TextField label="Start Date" type="date" size="small" slotProps={{ inputLabel: { shrink: true } }} value={editForm.startDate} onChange={e => setEditForm(p => ({...p, startDate: e.target.value}))} />
                <TextField label="End Date" type="date" size="small" slotProps={{ inputLabel: { shrink: true } }} value={editForm.endDate} onChange={e => setEditForm(p => ({...p, endDate: e.target.value}))} />
                <TextField label="Call Duration (s)" type="number" size="small" value={String(editForm.callDurationSeconds)} onChange={e => { const v = e.target.value; setEditForm(p => ({...p, callDurationSeconds: v === '' ? '' : parseInt(v) || ''})); }} />
                <TextField label="Rest Duration (s)" type="number" size="small" value={String(editForm.restDurationSeconds)} onChange={e => { const v = e.target.value; setEditForm(p => ({...p, restDurationSeconds: v === '' ? '' : parseInt(v) || ''})); }} />
                <TextField label="Start Time" type="time" size="small" slotProps={{ inputLabel: { shrink: true } }} value={editForm.dayStartTime} onChange={e => setEditForm(p => ({...p, dayStartTime: e.target.value}))} />
                <TextField label="End Time" type="time" size="small" slotProps={{ inputLabel: { shrink: true } }} value={editForm.dayEndTime} onChange={e => setEditForm(p => ({...p, dayEndTime: e.target.value}))} />
              </Box>
              <Box sx={{ mb: 2 }}>
                <Typography variant="caption" color="text.secondary" sx={{ mb: 1, display: 'block' }}>Active Days</Typography>
                <Box sx={{ display: 'flex', gap: 0.5, flexWrap: 'wrap' }}>
                  {['Mon','Tue','Wed','Thu','Fri','Sat','Sun'].map(day => (
                    <Chip key={day} label={day} size="small" onClick={() => setEditForm(p => ({...p, activeDays: p.activeDays.includes(day) ? p.activeDays.filter(d => d !== day) : [...p.activeDays, day]}))} color={editForm.activeDays.includes(day) ? 'primary' : 'default'} variant={editForm.activeDays.includes(day) ? 'filled' : 'outlined'} sx={{ fontSize: '0.7rem' }} />
                  ))}
                </Box>
              </Box>
              <Box sx={{ display: 'flex', gap: 1 }}>
                <Button variant="contained" color="primary" onClick={() => updateScheduleMutation.mutate(editingSchedule.id)} disabled={updateScheduleMutation.isPending} sx={{ fontSize: '0.8rem' }}>
                  {updateScheduleMutation.isPending ? 'Saving...' : 'Save Changes'}
                </Button>
                <Button variant="outlined" onClick={() => setEditingSchedule(null)} sx={{ fontSize: '0.8rem' }}>Cancel</Button>
              </Box>
            </Paper>
          )}
          {schedules.length === 0 ? (
            <Paper sx={{ p: 4, textAlign: 'center', border: '1px solid', borderColor: 'divider', borderRadius: 3 }}>
              <Typography variant="body2" color="text.secondary">No schedules configured. Create one to automate calls.</Typography>
            </Paper>
          ) : (
            <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', lg: '1fr 1fr' }, gap: 2, alignItems: 'start' }}>
              {(schedules as any[]).map((s: any) => {
                const isExpanded = expandedSchedule === s.id;
                return (
                  <Paper key={s.id} elevation={0} sx={{ border: '1px solid', borderColor: s.isEnabled ? 'rgba(34,197,94,0.3)' : 'divider', borderRadius: 3, background: s.isEnabled ? 'linear-gradient(135deg, rgba(34,197,94,0.08) 0%, rgba(34,197,94,0.02) 100%)' : 'background.paper', transition: 'all 0.2s ease', overflow: 'hidden', '&:hover': { borderColor: s.isEnabled ? 'rgba(34,197,94,0.5)' : 'action.hover' } }}>
                    {/* Header - clickable to expand */}
                    <Box onClick={() => setExpandedSchedule(isExpanded ? null : s.id)} sx={{ p: { xs: 1.5, sm: 2 }, cursor: 'pointer' }}>
                      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', mb: 1.5 }}>
                        <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, flexWrap: 'wrap' }}>
                          <Chip label={s.isEnabled ? 'ACTIVE' : 'PAUSED'} size="small" color={s.isEnabled ? 'success' : 'default'} sx={{ fontWeight: 600, fontSize: '0.7rem' }} />
                          <Typography variant="body1" sx={{ fontWeight: 600 }}>{s.name}</Typography>
                        </Box>
                        <IconButton size="small" sx={{ flexShrink: 0 }}>{isExpanded ? <ExpandLessIcon /> : <ExpandMoreIcon />}</IconButton>
                      </Box>
                      <Typography variant="caption" color="text.secondary" sx={{ display: 'block', mb: 1.5 }}>{s.phoneNumber}</Typography>
                      <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr 1fr', sm: 'repeat(2, 1fr)' }, gap: 1, mb: 1 }}>
                        <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.5 }}>
                          <Typography variant="caption" color="text.secondary">📅</Typography>
                          <Typography variant="caption" color="text.secondary">{s.startDate?.split('T')[0]} → {s.endDate?.split('T')[0]}</Typography>
                        </Box>
                        <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.5 }}>
                          <Typography variant="caption" color="text.secondary">📞</Typography>
                          <Typography variant="caption" color="text.secondary">{Math.floor(s.callDurationSeconds / 60)}m call / {Math.floor(s.restDurationSeconds / 60)}m rest</Typography>
                        </Box>
                        <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.5 }}>
                          <Typography variant="caption" color="text.secondary">📊</Typography>
                          <Typography variant="caption" color="text.secondary">{s.totalCalls} calls ({s.totalCallMinutes}m total)</Typography>
                        </Box>
                        <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.5 }}>
                          <Typography variant="caption" color="text.secondary">🕐</Typography>
                          <Typography variant="caption" color="text.secondary">{s.dayStartTime && s.dayEndTime ? `${s.dayStartTime} - ${s.dayEndTime}` : 'All day'}</Typography>
                        </Box>
                      </Box>
                      <Typography variant="caption" color="text.secondary" sx={{ display: 'block', mb: 1.5, fontSize: '0.7rem' }}>
                        Days: {s.activeDays} {s.nextCallAt && `| Next: ${new Date(s.nextCallAt).toLocaleString(undefined, { year: 'numeric', month: '2-digit', day: '2-digit', hour: '2-digit', minute: '2-digit', second: '2-digit', hour12: false })}`}
                      </Typography>
                      <Box sx={{ display: 'flex', gap: 0.5 }} onClick={(e) => e.stopPropagation()}>
                        <Button size="small" variant="outlined" onClick={() => { setEditingSchedule(s); setEditForm({ name: s.name, phoneNumber: s.phoneNumber, callDurationSeconds: s.callDurationSeconds, restDurationSeconds: s.restDurationSeconds, activeDays: s.activeDays?.split(',') || ['Mon','Tue','Wed','Thu','Fri','Sat','Sun'], dayStartTime: s.dayStartTime || '', dayEndTime: s.dayEndTime || '', startDate: s.startDate ? s.startDate.split('T')[0] : '', endDate: s.endDate ? s.endDate.split('T')[0] : '' }); }} sx={{ fontSize: '0.7rem' }}>Edit</Button>
                        <Button size="small" variant="outlined" color={s.isEnabled ? 'warning' : 'success'} onClick={() => toggleScheduleMutation.mutate(s.id)} sx={{ fontSize: '0.7rem' }}>{s.isEnabled ? 'Pause' : 'Resume'}</Button>
                        {canDelete && <Button size="small" variant="outlined" color="error" onClick={() => setConfirmScheduleDelete(s.id)} sx={{ fontSize: '0.7rem' }}>Delete</Button>}
                      </Box>
                    </Box>
                    {/* Execution History - expandable */}
                    <Collapse in={isExpanded} timeout="auto">
                      <Box sx={{ borderTop: '1px solid', borderColor: 'divider', p: { xs: 1.5, sm: 2 }, bgcolor: 'action.hover' }}>
                        <ExecutionHistory scheduleId={s.id} scheduleName={s.name} />
                      </Box>
                    </Collapse>
                  </Paper>
                );
              })}
            </Box>
          )}
        </Box>
      </Box>

      <Box sx={{ display: activeTab === 3 ? 'block' : 'none' }}>
        <Box sx={{ width: '100%' }}>
          <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 1, flexDirection: { xs: 'column', sm: 'row' }, gap: 1 }}>
            <Typography variant="h6" sx={{ fontWeight: 600, fontSize: { xs: '0.95rem', sm: '1.1rem' }, display: 'flex', alignItems: 'center', gap: 1 }}>
              🎙️ {t('deviceDetail.callRecordings')}
            </Typography>
            <Box sx={{ display: 'flex', gap: 1, alignItems: 'center' }}>
              <Typography variant="caption" color="text.secondary">{filteredRecordings.length} {t('deviceDetail.recordings')}</Typography>
              {canDelete && (recordings as any[]).length > 0 && (
                batchDeleteMode ? (
                  <Box sx={{ display: 'flex', gap: 0.5 }}>
                    <Button size="small" variant="contained" color="error" disabled={selectedRecordings.size === 0 || batchDeleteMutation.isPending} onClick={() => setConfirmRecordingDelete('batch')} sx={{ fontSize: '0.7rem' }}>
                      {t('deviceDetail.delete')} ({selectedRecordings.size})
                    </Button>
                    <Button size="small" variant="outlined" onClick={() => { setBatchDeleteMode(false); setSelectedRecordings(new Set()); }} sx={{ fontSize: '0.7rem' }}>{t('deviceDetail.cancel')}</Button>
                  </Box>
                ) : (
                  <Button size="small" variant="outlined" color="error" onClick={() => setBatchDeleteMode(true)} sx={{ fontSize: '0.7rem' }}>{t('deviceDetail.batchDelete')}</Button>
                )
              )}
            </Box>
          </Box>
          {/* Filters */}
          {allRecordings.length > 0 && (() => {
            const hasActiveFilters = dateFilter !== 'all' || timeFilter !== 'all' || directionFilter !== 'all' || statusFilter !== 'all' || callerFilter !== 'all';
            const activeCount = [dateFilter !== 'all', timeFilter !== 'all', directionFilter !== 'all', statusFilter !== 'all', callerFilter !== 'all'].filter(Boolean).length;
            const activeLabels: string[] = [];
            if (dateFilter !== 'all') activeLabels.push(t(`deviceDetail.${dateFilter === '7days' ? 'last7Days' : dateFilter === '30days' ? 'last30Days' : dateFilter}`));
            if (timeFilter !== 'all') activeLabels.push(t(`deviceDetail.${timeFilter}`));
            if (directionFilter !== 'all') activeLabels.push(t(`deviceDetail.${directionFilter.toLowerCase()}`));
            if (statusFilter !== 'all') activeLabels.push(t(`deviceDetail.${statusFilter.toLowerCase()}`));
            if (callerFilter !== 'all') activeLabels.push(t(`deviceDetail.${callerFilter}`));
            return (
              <Box sx={{ mb: 2, border: '1px solid', borderColor: hasActiveFilters ? 'primary.main' : 'divider', borderRadius: 2, overflow: 'hidden' }}>
                <Box onClick={() => setFiltersExpanded(!filtersExpanded)} sx={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', p: { xs: 1.5, sm: 2 }, cursor: 'pointer', bgcolor: hasActiveFilters ? 'action.hover' : 'transparent', '&:hover': { bgcolor: 'action.hover' } }}>
                  <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, flexWrap: 'wrap', minWidth: 0 }}>
                    <Typography variant="body2" sx={{ fontSize: '0.85rem', fontWeight: 600 }}>{t('deviceDetail.filters')}</Typography>
                    {hasActiveFilters && !filtersExpanded && (
                      <Box sx={{ display: 'flex', gap: 0.5, flexWrap: 'wrap', minWidth: 0 }}>
                        <Chip label={`${activeCount}`} size="small" color="primary" sx={{ height: 20, fontSize: '0.7rem', fontWeight: 700 }} />
                        {activeLabels.slice(0, 3).map((label, i) => (
                          <Chip key={i} label={label} size="small" variant="outlined" sx={{ height: 20, fontSize: '0.65rem', maxWidth: 120, overflow: 'hidden', textOverflow: 'ellipsis' }} />
                        ))}
                        {activeLabels.length > 3 && <Typography variant="caption" sx={{ fontSize: '0.65rem', color: 'text.secondary' }}>+{activeLabels.length - 3}</Typography>}
                      </Box>
                    )}
                  </Box>
                  <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                    {hasActiveFilters && (
                      <Typography variant="caption" sx={{ fontSize: '0.7rem', color: 'text.secondary' }}>{filteredRecordings.length} {t('deviceDetail.recordings')}</Typography>
                    )}
                    {filtersExpanded ? <ExpandLessIcon sx={{ fontSize: '1.2rem', color: 'text.secondary' }} /> : <ExpandMoreIcon sx={{ fontSize: '1.2rem', color: 'text.secondary' }} />}
                  </Box>
                </Box>
                <Collapse in={filtersExpanded}>
                  <Box sx={{ px: { xs: 1.5, sm: 2 }, pb: 2, pt: 1, display: 'flex', flexDirection: 'column', gap: 1 }}>
                    <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                      <Typography variant="caption" sx={{ fontSize: '0.75rem', fontWeight: 600, color: 'text.secondary', minWidth: 60 }}>{t('deviceDetail.date')}:</Typography>
                      <Box sx={{ display: 'flex', gap: 0.5, flexWrap: 'wrap', flex: 1 }}>
                        {[
                          { key: 'all' as const, label: t('deviceDetail.all') },
                          { key: 'today' as const, label: t('deviceDetail.today') },
                          { key: '7days' as const, label: t('deviceDetail.last7Days') },
                          { key: '30days' as const, label: t('deviceDetail.last30Days') },
                          { key: 'custom' as const, label: t('deviceDetail.custom') },
                        ].map(f => (
                          <Chip key={f.key} label={f.label} size="small" onClick={() => { setDateFilter(f.key); setRecordingsPage(0); }} color={dateFilter === f.key ? 'primary' : 'default'} variant={dateFilter === f.key ? 'filled' : 'outlined'} sx={{ fontSize: '0.7rem', cursor: 'pointer' }} />
                        ))}
                        {dateFilter === 'custom' && (
                          <Box sx={{ display: 'flex', gap: 0.5, alignItems: 'center', ml: 0.5 }}>
                            <TextField type="date" size="small" value={customStartDate} onChange={e => setCustomStartDate(e.target.value)} slotProps={{ inputLabel: { shrink: true } }} sx={{ minWidth: 130 }} />
                            <Typography variant="caption" color="text.secondary">→</Typography>
                            <TextField type="date" size="small" value={customEndDate} onChange={e => setCustomEndDate(e.target.value)} slotProps={{ inputLabel: { shrink: true } }} sx={{ minWidth: 130 }} />
                          </Box>
                        )}
                      </Box>
                    </Box>
                    <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                      <Typography variant="caption" sx={{ fontSize: '0.75rem', fontWeight: 600, color: 'text.secondary', minWidth: 60 }}>{t('deviceDetail.timeRange')}:</Typography>
                      <Box sx={{ display: 'flex', gap: 0.5 }}>
                        {(['all', 'morning', 'afternoon', 'night', 'dawn'] as const).map(tf => (
                          <Chip key={tf} label={t(`deviceDetail.${tf === 'all' ? 'all' : tf}`)} size="small" onClick={() => { setTimeFilter(tf); setRecordingsPage(0); }} color={timeFilter === tf ? 'secondary' : 'default'} variant={timeFilter === tf ? 'filled' : 'outlined'} sx={{ fontSize: '0.7rem', cursor: 'pointer' }} />
                        ))}
                      </Box>
                    </Box>
                    <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                      <Typography variant="caption" sx={{ fontSize: '0.75rem', fontWeight: 600, color: 'text.secondary', minWidth: 60 }}>{t('deviceDetail.direction')}:</Typography>
                      <Box sx={{ display: 'flex', gap: 0.5 }}>
                        {(['all', 'Inbound', 'Outbound'] as const).map(df => (
                          <Chip key={df} label={df === 'all' ? t('deviceDetail.all') : t(`deviceDetail.${df.toLowerCase()}`)} size="small" onClick={() => { setDirectionFilter(df); setRecordingsPage(0); }} color={directionFilter === df ? 'info' : 'default'} variant={directionFilter === df ? 'filled' : 'outlined'} sx={{ fontSize: '0.7rem', cursor: 'pointer' }} />
                        ))}
                      </Box>
                    </Box>
                    <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                      <Typography variant="caption" sx={{ fontSize: '0.75rem', fontWeight: 600, color: 'text.secondary', minWidth: 60 }}>{t('deviceDetail.statusFilter')}:</Typography>
                      <Box sx={{ display: 'flex', gap: 0.5 }}>
                        {(['all', 'Completed', 'Recording', 'Failed'] as const).map(sf => (
                          <Chip key={sf} label={sf === 'all' ? t('deviceDetail.all') : t(`deviceDetail.${sf.toLowerCase()}`)} size="small" onClick={() => { setStatusFilter(sf); setRecordingsPage(0); }} color={statusFilter === sf ? 'success' : 'default'} variant={statusFilter === sf ? 'filled' : 'outlined'} sx={{ fontSize: '0.7rem', cursor: 'pointer' }} />
                        ))}
                      </Box>
                    </Box>
                    <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                      <Typography variant="caption" sx={{ fontSize: '0.75rem', fontWeight: 600, color: 'text.secondary', minWidth: 60 }}>{t('deviceDetail.userFilter')}:</Typography>
                      <Box sx={{ display: 'flex', gap: 0.5 }}>
                        {(['all', 'webrtc', 'schedule', 'external'] as const).map(uf => (
                          <Chip key={uf} label={t(`deviceDetail.${uf === 'all' ? 'allUsers' : uf}`)} size="small" onClick={() => { setCallerFilter(uf); setRecordingsPage(0); }} color={callerFilter === uf ? 'warning' : 'default'} variant={callerFilter === uf ? 'filled' : 'outlined'} sx={{ fontSize: '0.7rem', cursor: 'pointer' }} />
                        ))}
                      </Box>
                    </Box>
                    {hasActiveFilters && (
                      <Box sx={{ display: 'flex', justifyContent: 'flex-end', pt: 0.5 }}>
                        <Chip label={t('deviceDetail.clearFilters')} size="small" onClick={() => { setDateFilter('all'); setTimeFilter('all'); setDirectionFilter('all'); setStatusFilter('all'); setCallerFilter('all'); setCustomStartDate(''); setCustomEndDate(''); setRecordingsPage(0); }} color="default" variant="outlined" sx={{ fontSize: '0.65rem', cursor: 'pointer', borderStyle: 'dashed' }} />
                      </Box>
                    )}
                  </Box>
                </Collapse>
              </Box>
            );
          })()}
          {isRecordingsLoading ? (
            <Box sx={{ display: 'flex', justifyContent: 'center', alignItems: 'center', p: 4, border: '1px solid', borderColor: 'divider', borderRadius: 3 }}>
              <CircularProgress size={24} />
              <Typography variant="body2" sx={{ ml: 2, color: 'text.secondary' }}>{t('deviceDetail.loadingRecordings')}</Typography>
            </Box>
          ) : (recordings as any[]).length === 0 ? (
            <Paper elevation={0} sx={{ p: 4, textAlign: 'center', border: '1px solid', borderColor: 'divider', borderRadius: 3 }}>
              <Typography variant="body2" color="text.secondary">{t('deviceDetail.noRecordings')}</Typography>
            </Paper>
          ) : (
            <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
              <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                <Typography variant="caption" color="text.secondary">
                  {recordingsPage * RECORDINGS_PER_PAGE + 1}-{Math.min((recordingsPage + 1) * RECORDINGS_PER_PAGE, allRecordings.length)} de {allRecordings.length}
                </Typography>
                <Box sx={{ display: 'flex', gap: 0.5 }}>
                  <Button size="small" disabled={recordingsPage === 0} onClick={() => setRecordingsPage(p => p - 1)} sx={{ fontSize: '0.7rem' }}>←</Button>
                  {Array.from({ length: Math.min(recordingsTotalPages, 5) }, (_, i) => {
                    const startPage = Math.max(0, Math.min(recordingsPage - 2, recordingsTotalPages - 5));
                    const page = startPage + i;
                    if (page >= recordingsTotalPages) return null;
                    return (
                      <Button key={page} size="small" variant={page === recordingsPage ? 'contained' : 'outlined'} onClick={() => setRecordingsPage(page)} sx={{ fontSize: '0.7rem', minWidth: 28 }}>
                        {page + 1}
                      </Button>
                    );
                  })}
                  <Button size="small" disabled={recordingsPage >= recordingsTotalPages - 1} onClick={() => setRecordingsPage(p => p + 1)} sx={{ fontSize: '0.7rem' }}>→</Button>
                </Box>
              </Box>
              {pagedRecordings.map((rec: any) => (
                <Paper key={rec.id} elevation={0} onClick={() => batchDeleteMode && setSelectedRecordings(p => { const n = new Set(p); n.has(rec.id) ? n.delete(rec.id) : n.add(rec.id); return n; })} sx={{ border: '1px solid', borderColor: batchDeleteMode && selectedRecordings.has(rec.id) ? 'error.main' : rec.status === 'Recording' ? 'rgba(34,197,94,0.3)' : 'rgba(255,255,255,0.08)', borderRadius: 3, background: batchDeleteMode && selectedRecordings.has(rec.id) ? 'rgba(239,68,68,0.05)' : rec.status === 'Completed' ? 'linear-gradient(135deg, rgba(34,197,94,0.05) 0%, rgba(34,197,94,0.02) 100%)' : 'linear-gradient(135deg, rgba(255,255,255,0.05) 0%, rgba(255,255,255,0.02) 100%)', cursor: batchDeleteMode ? 'pointer' : 'default', transition: 'all 0.2s ease', overflow: 'hidden', '&:hover': { borderColor: batchDeleteMode ? 'error.main' : 'rgba(255,255,255,0.15)' } }}>
                  <Box sx={{ p: { xs: 2, sm: 2.5 } }}>
                    <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', mb: 1.5 }}>
                      <Box sx={{ display: 'flex', alignItems: 'center', gap: 1.5, flexWrap: 'wrap' }}>
                        <Chip label={rec.status} size="small" color={rec.status === 'Completed' ? 'success' : rec.status === 'Recording' ? 'warning' : 'error'} sx={{ fontWeight: 700, fontSize: '0.75rem', height: 26 }} />
                        <Typography variant="h6" sx={{ fontWeight: 700, fontSize: { xs: '1rem', sm: '1.15rem' } }}>{rec.phoneNumber}</Typography>
                        <Typography variant="body2" color="text.secondary" sx={{ fontSize: '0.85rem' }}>{rec.direction}</Typography>
                      </Box>
                      <Box sx={{ display: 'flex', gap: 1, alignItems: 'center' }}>
                        {rec.status === 'Completed' && (
                          <IconButton size="medium" color="primary" href={api.getRecordingDownloadUrl(rec.id)} download title={t('deviceDetail.recordingsDownload')} sx={{ '&:hover': { transform: 'scale(1.1)' } }}>
                            <DownloadIcon />
                          </IconButton>
                        )}
                        {canDelete && (
                          <IconButton size="medium" color="error" onClick={() => setConfirmRecordingDelete(rec.id)} disabled={deleteRecordingMutation.isPending} sx={{ '&:hover': { transform: 'scale(1.1)' } }}>
                            <DeleteIcon />
                          </IconButton>
                        )}
                      </Box>
                    </Box>
                    {rec.status === 'Completed' && (
                      <Box sx={{ mb: 2 }}>
                        <AudioPlayerWithControls src={api.getRecordingAudioUrl(rec.id)} />
                      </Box>
                    )}
                    <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', sm: '1fr 1fr' }, gap: { xs: 1.5, sm: 2 }, mt: 1.5, pt: 1.5, borderTop: '1px solid', borderColor: 'divider' }}>
                      <Box sx={{ display: 'flex', alignItems: 'baseline', gap: 1 }}>
                        <Typography variant="body2" sx={{ fontSize: '0.8rem', fontWeight: 600, color: 'text.secondary', minWidth: 65 }}>{t('deviceDetail.date')}</Typography>
                        <Typography variant="body2" sx={{ fontSize: '0.9rem', color: 'text.primary' }}>{parseTimestamp(rec.startedAt).toLocaleString()}</Typography>
                      </Box>
                      <Box sx={{ display: 'flex', alignItems: 'baseline', gap: 1 }}>
                        <Typography variant="body2" sx={{ fontSize: '0.8rem', fontWeight: 600, color: 'text.secondary', minWidth: 65 }}>{t('deviceDetail.duration')}</Typography>
                        <Typography variant="body2" sx={{ fontSize: '0.9rem', color: 'text.primary' }}>{rec.durationSeconds ? `${Math.floor(rec.durationSeconds / 60)}m ${rec.durationSeconds % 60}s` : '-'}</Typography>
                      </Box>
                      {rec.callerInfo && (
                        <Box sx={{ display: 'flex', alignItems: 'baseline', gap: 1 }}>
                          <Typography variant="body2" sx={{ fontSize: '0.8rem', fontWeight: 600, color: 'text.secondary', minWidth: 65 }}>{t('deviceDetail.user')}</Typography>
                          <Typography variant="body2" sx={{ fontSize: '0.9rem', color: 'text.primary', overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>{rec.callerInfo}</Typography>
                        </Box>
                      )}
                      <Box sx={{ display: 'flex', alignItems: 'baseline', gap: 1 }}>
                        <Typography variant="body2" sx={{ fontSize: '0.8rem', fontWeight: 600, color: 'text.secondary', minWidth: 65 }}>{t('deviceDetail.size')}</Typography>
                        <Typography variant="body2" sx={{ fontSize: '0.9rem', color: 'text.primary' }}>{rec.fileSizeBytes > 0 ? `${(rec.fileSizeBytes / 1024).toFixed(1)} KB` : '-'}</Typography>
                      </Box>
                    </Box>
                    {rec.maxBer !== undefined && rec.maxBer !== null && (
                      <Box sx={{ mt: 1.5 }}>
                        <Chip label={`Max BER: ${rec.maxBer}`} size="small" color={rec.maxBer === 0 ? 'success' : rec.maxBer < 5 ? 'warning' : 'error'} sx={{ fontWeight: 700, fontSize: '0.8rem', height: 26 }} />
                      </Box>
                    )}
                  </Box>
                </Paper>
              ))}
            </Box>
          )}
        </Box>
      </Box>

      {/* Mobile: Map at the bottom - only in Overview tab */}
      {activeTab === 0 && (
        <Box sx={{ mb: 2, mt: 1, display: { xs: 'block', lg: 'none' } }}>
          <RadarMap devices={devicesWithLoc} activeCall={activeCall} height={250} zoom={12} deviceTelemetry={{ rssi: rssi?.value, ber: ber?.value }} />
        </Box>
      )}

      <ConfirmModal open={confirmOpen} title={t("devices.delete")} content={`Are you sure you want to delete device "${device.deviceName}"? This action cannot be undone.`} confirmText={t("devices.delete")} cancelText={t("rules.cancel")} confirmColor="error" onConfirm={confirmDelete} onCancel={() => setConfirmOpen(false)} />
      <ConfirmModal open={!!confirmScheduleDelete} title={t("scheduling.delete")} content={t("scheduling.deleteConfirm")} confirmText={t("scheduling.delete")} cancelText={t("rules.cancel")} confirmColor="error" onConfirm={() => { if (confirmScheduleDelete) { deleteScheduleMutation.mutate(confirmScheduleDelete); setConfirmScheduleDelete(null); } }} onCancel={() => setConfirmScheduleDelete(null)} />
      <ConfirmModal open={!!confirmRecordingDelete} title={confirmRecordingDelete === 'batch' ? `Delete ${selectedRecordings.size} recordings` : t("device.deleteRecording")} content={confirmRecordingDelete === 'batch' ? `Are you sure you want to delete ${selectedRecordings.size} selected recordings? This action cannot be undone.` : t("recordings.deleteConfirm")} confirmText={t("device.delete")} cancelText={t("rules.cancel")} confirmColor="error" onConfirm={() => { if (confirmRecordingDelete === 'batch') { batchDeleteMutation.mutate(Array.from(selectedRecordings)); } else if (confirmRecordingDelete) { deleteRecordingMutation.mutate(confirmRecordingDelete); } setConfirmRecordingDelete(null); }} onCancel={() => setConfirmRecordingDelete(null)} />
    </Box>
  );
}

const PRESET_COMMANDS = [
  { type: 'GET_STATUS', label: 'STATUS' },
  { type: 'GET_TELEMETRY', label: 'TELEMETRY' },
  { type: 'GET_RSSI', label: 'RSSI' },
  { type: 'GET_BATTERY', label: 'BATTERY' },
  { type: 'GET_GPS', label: 'GPS' },
  { type: 'GET_ALARMS', label: 'ALARMS' },
  { type: 'RESTART', label: 'RESTART' },
];

function TerminalCommandsTab({ deviceId, canExecute = true }: { deviceId: string; canExecute?: boolean }) {
  const queryClient = useQueryClient();
  const [inputText, setInputText] = useState('');
  const bottomRef = useRef<HTMLDivElement>(null);

  const { data: commands = [], isLoading } = useQuery({
    queryKey: ['commands', deviceId],
    queryFn: () => api.getDeviceCommands(deviceId, 50),
    refetchInterval: 5000,
  });

  const sendCommandMutation = useMutation({
    mutationFn: ({ commandType, parameters }: { commandType: string; parameters?: Record<string, any> }) =>
      api.sendCommand(deviceId, commandType, parameters),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['commands', deviceId] });
      setInputText('');
    },
  });

  useEffect(() => {
    if (bottomRef.current) {
      bottomRef.current.scrollIntoView({ behavior: 'smooth' });
    }
  }, [commands]);

  const handleSend = (e: React.FormEvent) => {
    e.preventDefault();
    if (!inputText.trim()) return;
    const parts = inputText.trim().split(' ');
    const commandType = parts[0];
    let parameters: Record<string, any> | undefined;
    
    if (parts.length > 1) {
      try {
        const jsonStr = parts.slice(1).join(' ');
        parameters = JSON.parse(jsonStr);
      } catch (err) {
        parameters = { payload: parts.slice(1).join(' ') };
      }
    }

    sendCommandMutation.mutate({ commandType, parameters });
  };

  return (
    <Box sx={{
      backgroundColor: '#0a0a0f',
      color: '#00ff00',
      fontFamily: '"Fira Code", "Courier New", monospace',
      borderRadius: 3,
      p: 2,
      border: '1px solid #1f2937',
      boxShadow: 'inset 0 0 20px rgba(0,0,0,0.5), 0 0 15px rgba(0, 255, 0, 0.05)',
      display: 'flex',
      flexDirection: 'column',
      height: 600,
      position: 'relative',
      overflow: 'hidden'
    }}>
      {/* Scanline overlay */}
      <Box sx={{
        position: 'absolute', top: 0, left: 0, right: 0, bottom: 0,
        background: 'linear-gradient(rgba(18, 16, 16, 0) 50%, rgba(0, 0, 0, 0.25) 50%), linear-gradient(90deg, rgba(255, 0, 0, 0.06), rgba(0, 255, 0, 0.02), rgba(0, 0, 255, 0.06))',
        backgroundSize: '100% 4px, 3px 100%',
        pointerEvents: 'none',
        zIndex: 10,
        opacity: 0.6
      }} />

      {/* Header */}
      <Box sx={{ zIndex: 1, borderBottom: '1px solid #1f2937', pb: 1, mb: 2 }}>
        <Typography sx={{ color: '#00ff00', fontFamily: 'inherit', fontSize: '0.85rem', fontWeight: 700, textShadow: '0 0 5px #00ff00' }}>
          SATCOM TERMINAL v2.4.1 // SECURE UPLINK ESTABLISHED
        </Typography>
        <Typography sx={{ color: '#4b5563', fontFamily: 'inherit', fontSize: '0.75rem' }}>
          {'>'} AWAITING DIRECTIVES...
        </Typography>
      </Box>
      
      {/* Terminal output */}
      <Box sx={{ flex: 1, overflowY: 'auto', zIndex: 1, display: 'flex', flexDirection: 'column', gap: 1.5, pb: 2, 
        '&::-webkit-scrollbar': { width: '8px' },
        '&::-webkit-scrollbar-track': { background: '#0a0a0f' },
        '&::-webkit-scrollbar-thumb': { background: '#1f2937', borderRadius: '4px' }
      }}>
        {isLoading ? (
          <Typography sx={{ color: '#00ff00', fontFamily: 'inherit', fontSize: '0.85rem' }}>{'>'} LOADING DATABANKS...</Typography>
        ) : (
          [...(commands || [])].reverse().map((cmd: any) => (
            <Box key={cmd.id}>
              <Typography sx={{ color: '#60a5fa', fontFamily: 'inherit', fontSize: '0.85rem' }}>
                [{parseTimestamp(cmd.sentAt).toLocaleTimeString()}] root@sat-link:~# {cmd.commandType}
              </Typography>
              <Typography sx={{ 
                color: cmd.status === 'Completed' ? '#4ade80' : cmd.status === 'Failed' ? '#f87171' : '#c084fc', 
                fontFamily: 'inherit', fontSize: '0.85rem', ml: 2,
                textShadow: cmd.status === 'Completed' ? '0 0 5px rgba(74, 222, 128, 0.5)' : cmd.status === 'Failed' ? '0 0 5px rgba(248, 113, 113, 0.5)' : 'none'
              }}>
                {'>'} STATUS: {cmd.status.toUpperCase()} 
                {cmd.executionTime?.totalSeconds != null ? ` [${cmd.executionTime.totalSeconds.toFixed(2)}s]` : ''}
              </Typography>
              {(cmd.resultOutput || cmd.errorMessage) && (
                <Typography sx={{ color: '#9ca3af', fontFamily: 'inherit', fontSize: '0.8rem', ml: 2, whiteSpace: 'pre-wrap' }}>
                  {cmd.resultOutput || cmd.errorMessage}
                </Typography>
              )}
            </Box>
          ))
        )}
        <div ref={bottomRef} />
      </Box>

      {/* Preset Buttons */}
      {canExecute && (
        <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, mt: 1, mb: 2, zIndex: 1 }}>
          {PRESET_COMMANDS.map(cmd => (
            <Button
              key={cmd.type}
              size="small"
              onClick={() => { setInputText(cmd.type); sendCommandMutation.mutate({ commandType: cmd.type }); }}
              disabled={sendCommandMutation.isPending}
              sx={{
                color: '#4ade80',
                borderColor: '#4ade80',
                fontFamily: '"Fira Code", "Courier New", monospace',
                fontSize: '0.7rem',
                border: '1px solid',
                backgroundColor: 'rgba(74, 222, 128, 0.05)',
                '&:hover': {
                  backgroundColor: 'rgba(74, 222, 128, 0.2)',
                  boxShadow: '0 0 10px rgba(74, 222, 128, 0.4)',
                }
              }}
            >
              {cmd.label}
            </Button>
          ))}
        </Box>
      )}

      {/* Input area */}
      <Box component="form" onSubmit={handleSend} sx={{ display: 'flex', alignItems: 'center', gap: 1, zIndex: 1, borderTop: '1px solid #1f2937', pt: 2 }}>
        <Typography sx={{ color: '#60a5fa', fontFamily: 'inherit', mr: 1, fontSize: '0.9rem' }}>root@sat-link:~#</Typography>
        <input 
          autoFocus
          disabled={!canExecute || sendCommandMutation.isPending}
          value={inputText}
          onChange={e => setInputText(e.target.value)}
          style={{
            flex: 1,
            background: 'transparent',
            border: 'none',
            outline: 'none',
            color: '#f3f4f6',
            fontFamily: '"Fira Code", "Courier New", monospace',
            fontSize: '0.9rem',
            textShadow: '0 0 5px rgba(243, 244, 246, 0.3)'
          }}
          placeholder={sendCommandMutation.isPending ? 'TRANSMITTING...' : 'Enter command... (e.g. GET_STATUS)'}
        />
        <Button
          type="submit"
          size="small"
          disabled={!canExecute || !inputText.trim() || sendCommandMutation.isPending}
          sx={{
            color: '#00ff00',
            borderColor: '#00ff00',
            fontFamily: '"Fira Code", "Courier New", monospace',
            fontSize: '0.75rem',
            border: '1px solid',
            backgroundColor: 'rgba(0, 255, 0, 0.1)',
            minWidth: 60,
            '&:hover': { backgroundColor: 'rgba(0, 255, 0, 0.3)', boxShadow: '0 0 10px rgba(0, 255, 0, 0.4)' },
            '&:disabled': { borderColor: '#374151', color: '#374151' }
          }}
        >
          {sendCommandMutation.isPending ? '...' : 'SEND'}
        </Button>
      </Box>
    </Box>
  );
}
