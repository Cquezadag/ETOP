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

const statusColors: Record<string, string> = {
  Online: '#22c55e',
  Offline: 'var(--text-secondary)',
  Degraded: '#eab308',
  Maintenance: '#f97316',
  Decommissioned: '#ef4444',
};

const commandStatusColors: Record<string, string> = {
  Completed: '#22c55e',
  Failed: '#ef4444',
  TimedOut: '#f97316',
  InProgress: '#3b82f6',
  Dispatched: '#a78bfa',
  Pending: 'var(--text-secondary)',
};

const severityColors: Record<string, string> = {
  Critical: '#ef4444',
  High: '#f97316',
  Medium: '#eab308',
  Low: '#22c55e',
};

function InfoRow({ label, value }: { label: string; value: string | null | undefined }) {
  return (
    <div style={{ display: 'flex', justifyContent: 'space-between', padding: '8px 0', borderBottom: '1px solid var(--border-color)' }}>
      <span style={{ color: 'var(--text-secondary)', fontSize: 13 }}>{label}</span>
      <span style={{ color: 'var(--text-primary)', fontSize: 13, fontWeight: 500 }}>{value || '-'}</span>
    </div>
  );
}

function StatCard({ label, value, color }: { label: string; value: number | string; color: string }) {
  return (
    <div style={{
      background: 'var(--bg-paper)',
      borderRadius: 10,
      padding: '16px 20px',
      border: '1px solid var(--border-hover)',
      textAlign: 'center',
    }}>
      <div style={{ fontSize: 28, fontWeight: 700, color }}>{value}</div>
      <div style={{ fontSize: 12, color: 'var(--text-secondary)', marginTop: 4 }}>{label}</div>
    </div>
  );
}

function AudioPlayerWithControls({ src }: { src: string }) {
  const audioRef = useRef<HTMLAudioElement>(null);
  const handleSeek = (amount: number) => {
    if (audioRef.current) {
      audioRef.current.currentTime += amount;
    }
  };

  return (
    <div style={{ display: 'flex', alignItems: 'center', gap: 6, background: 'var(--bg-paper)', borderRadius: 8, padding: '4px', border: '1px solid var(--border-color)' }}>
      <button 
        onClick={() => handleSeek(-10)} 
        title="Retroceder 10s" 
        style={{ padding: '4px 8px', borderRadius: 4, background: 'var(--bg-color)', border: '1px solid var(--border-color)', cursor: 'pointer', color: 'var(--text-primary)', fontWeight: 'bold' }}>
        -10s
      </button>
      <audio ref={audioRef} controls src={src} style={{ height: 32, outline: 'none' }} />
      <button 
        onClick={() => handleSeek(10)} 
        title="Adelantar 10s" 
        style={{ padding: '4px 8px', borderRadius: 4, background: 'var(--bg-color)', border: '1px solid var(--border-color)', cursor: 'pointer', color: 'var(--text-primary)', fontWeight: 'bold' }}>
        +10s
      </button>
    </div>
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
  const [activeTab, setActiveTab] = useState<'overview' | 'commands' | 'schedule' | 'recordings'>('overview');
  const [phoneNumber, setPhoneNumber] = useState('');
  const canUpdate = hasPermission('device:update');
  const canDelete = hasPermission('device:delete');
  const [confirmOpen, setConfirmOpen] = useState(false);
  const confirmDelete = async () => {
    await deleteDevice.mutateAsync(id || '', { onSuccess: () => navigate('/devices') });
    setConfirmOpen(false);
  };
  const canCommand = hasPermission('device:command');
  const sendCommandMutation = useMutation({
    mutationFn: ({ commandType, parameters }: { commandType: string; parameters?: Record<string, any> }) =>
      api.sendCommand(id || '', commandType, parameters),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['deviceDetails', id] });
      setTimeout(() => queryClient.invalidateQueries({ queryKey: ['deviceDetails', id] }), 2000);
    },
  });

  const { data: schedules = [] } = useQuery({
    queryKey: ['schedules', id],
    queryFn: () => api.getSchedules(id || ''),
    enabled: !!id,
  });

  const { data: recordings = [] } = useQuery({
    queryKey: ['recordings', id],
    queryFn: () => api.getRecordings(id || ''),
    enabled: !!id,
  });

  const [playingRecordingId, setPlayingRecordingId] = useState<string | null>(null);
  const [audioRef, setAudioRef] = useState<HTMLAudioElement | null>(null);

  const [showScheduleForm, setShowScheduleForm] = useState(false);
  const [scheduleForm, setScheduleForm] = useState({
    name: 'Free Inmarsat 24h',
    phoneNumber: '+870776999999',
    startDate: new Date().toISOString().split('T')[0],
    endDate: new Date(Date.now() + 86400000).toISOString().split('T')[0],
    callDurationSeconds: 300,
    restDurationSeconds: 300,
    activeDays: ['Mon','Tue','Wed','Thu','Fri','Sat','Sun'],
    dayStartTime: '',
    dayEndTime: '',
  });

  const createScheduleMutation = useMutation({
    mutationFn: () => api.createSchedule({
      deviceId: id || '',
      phoneNumber: scheduleForm.phoneNumber,
      name: scheduleForm.name,
      isEnabled: true,
      startDate: scheduleForm.startDate + 'T00:00:00',
      endDate: scheduleForm.endDate + 'T23:59:59',
      callDurationSeconds: scheduleForm.callDurationSeconds,
      restDurationSeconds: scheduleForm.restDurationSeconds,
      activeDays: scheduleForm.activeDays.join(','),
      dayStartTime: scheduleForm.dayStartTime || null,
      dayEndTime: scheduleForm.dayEndTime || null,
    }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['schedules', id] });
      setShowScheduleForm(false);
    },
  });

  const toggleScheduleMutation = useMutation({
    mutationFn: (scheduleId: string) => api.toggleSchedule(scheduleId),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['schedules', id] }),
  });

  const deleteScheduleMutation = useMutation({
    mutationFn: (scheduleId: string) => api.deleteSchedule(scheduleId),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['schedules', id] }),
  });

  const [callDuration, setCallDuration] = useState(0);
  const [amiCallActive, setAmiCallActive] = useState(false);
  const [currentPhoneNumber, setCurrentPhoneNumber] = useState<string>('');
  const callStartedAtRef = useRef<number | null>(null);

  const { data: activeCall } = useQuery({
    queryKey: ['activeCall', id],
    queryFn: () => api.getActiveCall(id || ''),
    refetchInterval: 2000,
    enabled: !!id,
  });

  const { device, recentTelemetry, recentCommands, activeIncidents, stats } = data ?? ({} as any);
  const callActive = recentTelemetry?.find((t: any) => t.streamName === 'call-status' && t.metricName === 'call-active');
  const isInCall = amiCallActive || (callActive && callActive.value === 1);

  useEffect(() => {
    if (activeCall && typeof activeCall.isActive === 'boolean') {
      setAmiCallActive(activeCall.isActive);
      if (activeCall.isActive) {
        if (activeCall.startedAt) {
          if (callStartedAtRef.current === null) {
            // We use the backend's elapsedSeconds to calculate exactly when the call started relative to the LOCAL clock
            // This completely eliminates any timezone/clock mismatch issues between server and client
            const backendElapsed = activeCall.elapsedSeconds || 0;
            callStartedAtRef.current = Date.now() - (backendElapsed * 1000);
          }
          if (activeCall.phoneNumber) {
            setCurrentPhoneNumber(activeCall.phoneNumber);
          }
        } else {
          callStartedAtRef.current = null;
          setCurrentPhoneNumber('');
        }
      } else {
        callStartedAtRef.current = null;
        setCurrentPhoneNumber('');
      }
    }
  }, [activeCall]);
  const rssi = recentTelemetry?.find((t: any) => t.metricName === 'rssi');
  const ber = recentTelemetry?.find((t: any) => t.metricName === 'ber');

  useEffect(() => {
    if (isInCall) {
      const tick = () => {
        if (callStartedAtRef.current) {
          setCallDuration(Math.max(0, Math.floor((Date.now() - callStartedAtRef.current) / 1000)));
        }
      };
      tick();
      const interval = setInterval(tick, 1000);
      return () => clearInterval(interval);
    } else {
      setCallDuration(0);
    }
  }, [isInCall, activeCall]);

  const formatDuration = (seconds: number) => {
    const m = Math.floor(seconds / 60);
    const s = seconds % 60;
    return `${m.toString().padStart(2, '0')}:${s.toString().padStart(2, '0')}`;
  };

  if (isLoading) return <div style={{ color: 'var(--text-secondary)', padding: 24 }}>Loading device details...</div>;
  if (error) return <div style={{ color: '#ef4444', padding: 24 }}>Error loading device details</div>;
  if (!data) return <div style={{ color: 'var(--text-secondary)', padding: 24 }}>Device not found</div>;

  return (
    <div style={{ padding: 24, maxWidth: 1400 }}>
      {/* Header */}
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 24 }}>
        <div style={{ display: 'flex', alignItems: 'center', gap: 16 }}>
          <button
            onClick={() => navigate('/devices')}
            style={{
              padding: '8px 12px', borderRadius: 6,
              background: 'var(--bg-surface)', border: '1px solid var(--border-hover)',
              color: 'var(--text-secondary)', fontSize: 13, cursor: 'pointer',
            }}
          >
            &larr; Back
          </button>
          <div>
            <h1 style={{ fontSize: 22, fontWeight: 700, color: 'var(--text-primary)', margin: 0 }}>{device.deviceName}</h1>
            <div style={{ display: 'flex', gap: 12, alignItems: 'center', marginTop: 4 }}>
              <span style={{
                display: 'inline-block',
                padding: '3px 10px',
                borderRadius: 12,
                fontSize: 12,
                fontWeight: 600,
                background: `${statusColors[device.status] || 'var(--text-secondary)'}22`,
                color: statusColors[device.status] || 'var(--text-secondary)',
              }}>
                {device.status}
              </span>
              <span style={{ color: 'var(--text-secondary)', fontSize: 12 }}>{device.serialNumber}</span>
            </div>
          </div>
        </div>
        <div style={{ display: 'flex', gap: 8, alignItems: 'center' }}>
          {rssi && (
            <div style={{
              padding: '6px 12px', borderRadius: 8,
              background: 'var(--bg-paper)', border: '1px solid var(--border-hover)',
              textAlign: 'center',
            }}>
              <div style={{ fontSize: 18, fontWeight: 700, color: rssi.value >= 20 ? '#22c55e' : rssi.value >= 10 ? '#eab308' : '#ef4444' }}>
                {rssi.value}
              </div>
              <div style={{ fontSize: 10, color: 'var(--text-secondary)' }}>RSSI</div>
            </div>
          )}
          {ber !== undefined && (
            <div style={{
              padding: '6px 12px', borderRadius: 8,
              background: 'var(--bg-paper)', border: '1px solid var(--border-hover)',
              textAlign: 'center',
            }}>
              <div style={{ fontSize: 18, fontWeight: 700, color: ber.value === 0 ? '#22c55e' : '#eab308' }}>
                {ber.value}
              </div>
              <div style={{ fontSize: 10, color: 'var(--text-secondary)' }}>BER</div>
            </div>
          )}
          {canUpdate && (
            <button
              onClick={() => navigate(`/devices/${id}/edit`)}
              style={{
                padding: '8px 16px', borderRadius: 6,
                background: 'var(--bg-surface)', border: '1px solid var(--border-hover)',
                color: '#3b82f6', fontSize: 13, fontWeight: 500, cursor: 'pointer',
              }}
            >{t('device.edit')}</button>
          )}
          {canDelete && (
            <button
              onClick={() => setConfirmOpen(true)}
              style={{
                padding: '8px 16px', borderRadius: 6,
                background: 'var(--bg-surface)', border: '1px solid var(--border-hover)',
                color: '#ef4444', fontSize: 13, fontWeight: 500, cursor: 'pointer',
              }}
            >Delete</button>
          )}
        </div>
      </div>

      {/* Phone Dialpad & Softphone */}
      <div style={{
        display: 'flex',
        flexWrap: 'wrap',
        gap: 24,
        marginBottom: 24,
        alignItems: 'flex-start',
      }}>
      {/* Left: Standard Dialer */}
      <div style={{
        background: 'var(--bg-paper)',
        borderRadius: 16,
        border: `1px solid ${isInCall ? '#22c55e44' : 'var(--border-color)'}`,
        padding: 20,
        boxShadow: isInCall ? '0 0 30px #22c55e15' : 'none',
        flex: '1 1 300px',
        maxWidth: 380,
      }}>
        {/* Call Status */}
        {isInCall && (
          <div style={{ textAlign: 'center', marginBottom: 12 }}>
            <div style={{
              display: 'inline-flex', alignItems: 'center', gap: 8,
              padding: '8px 16px', borderRadius: 16,
              background: '#22c55e18', border: '1px solid #22c55e44',
            }}>
              <span style={{
                width: 10, height: 10, borderRadius: '50%',
                background: '#22c55e',
                animation: 'pulse 1.5s ease-in-out infinite',
                boxShadow: '0 0 10px #22c55e',
              }} />
              <span style={{ color: '#22c55e', fontSize: 13, fontWeight: 600 }}>
                Llamada en curso{currentPhoneNumber ? ` a ${currentPhoneNumber}` : ''}
              </span>
              <span style={{
                fontFamily: 'monospace',
                fontSize: 16,
                fontWeight: 700,
                color: '#22c55e',
                background: 'var(--success-bg)',
                padding: '2px 10px',
                borderRadius: 8,
                border: '1px solid #22c55e44',
                letterSpacing: 1,
              }}>
                {formatDuration(callDuration)}
              </span>
            </div>
            <div style={{ color: 'var(--text-secondary)', fontSize: 11, marginTop: 6 }}>
              Calling: <span style={{ color: '#3b82f6', fontFamily: 'monospace' }}>{phoneNumber || 'Scheduled'}</span>
            </div>
          </div>
        )}

        {/* Number Display */}
        <div style={{
          padding: '10px 14px', marginBottom: 12,
          background: 'var(--bg-default)', borderRadius: 12,
          border: `1px solid ${isInCall ? '#22c55e44' : 'var(--border-color)'}`,
          textAlign: 'right',
          minHeight: 44,
          display: 'flex', alignItems: 'center', justifyContent: 'flex-end',
        }}>
          <span style={{
            color: isInCall ? '#22c55e' : 'var(--text-primary)',
            fontSize: 20, fontWeight: 500,
            fontFamily: 'monospace',
            letterSpacing: 1,
          }}>
            {phoneNumber || <span style={{ color: 'var(--text-secondary)' }}>{t('dialer.enterNumber')}</span>}
          </span>
        </div>

        {/* Quick Dial Buttons */}
        <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 8, marginBottom: 12 }}>
          <button
            onClick={() => setPhoneNumber('+870776999999')}
            disabled={isInCall}
            style={{
              padding: '8px 10px', borderRadius: 8,
              background: 'var(--bg-surface)', border: '1px solid #2a5a8a',
              color: '#3b82f6', fontSize: 11, fontWeight: 600,
              cursor: isInCall ? 'not-allowed' : 'pointer',
              opacity: isInCall ? 0.5 : 1,
              textAlign: 'center',
            }}
          >
            <div style={{ fontSize: 14, marginBottom: 2 }}>&#9742;</div>
            {t('dialer.freeInmarsat')}
          </button>
          <button
            onClick={() => setPhoneNumber('+870776591234')}
            disabled={isInCall}
            style={{
              padding: '8px 10px', borderRadius: 8,
              background: '#1e3a2f', border: '1px solid #2a8a5a',
              color: '#22c55e', fontSize: 11, fontWeight: 600,
              cursor: isInCall ? 'not-allowed' : 'pointer',
              opacity: isInCall ? 0.5 : 1,
              textAlign: 'center',
            }}
          >
            <div style={{ fontSize: 14, marginBottom: 2 }}>&#127908;</div>
            {t('dialer.voicemail')}
          </button>
        </div>

        {/* Numeric Keypad */}
        <div style={{ display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gap: 8, marginBottom: 12 }}>
          {['1','2','3','4','5','6','7','8','9','*','0','#'].map(key => (
            <button
              key={key}
              onClick={() => { if (!isInCall) setPhoneNumber(p => p + key); }}
              disabled={isInCall}
              style={{
                padding: '10px 0', borderRadius: 10,
                background: 'var(--bg-default)', border: '1px solid var(--border-hover)',
                color: 'var(--text-primary)', fontSize: 18, fontWeight: 500,
                cursor: isInCall ? 'not-allowed' : 'pointer',
                opacity: isInCall ? 0.5 : 1,
                transition: 'all 0.1s',
              }}
              onMouseDown={e => { if (!isInCall) e.currentTarget.style.background = 'var(--border-color)'; }}
              onMouseUp={e => { e.currentTarget.style.background = 'var(--bg-default)'; }}
              onMouseLeave={e => { e.currentTarget.style.background = 'var(--bg-default)'; }}
            >
              {key}
            </button>
          ))}
        </div>

        {/* Action Buttons */}
        <div style={{ display: 'flex', gap: 10 }}>
          <button
            onClick={() => setPhoneNumber(p => p.slice(0, -1))}
            disabled={isInCall || !phoneNumber}
            style={{
              flex: 1, padding: '10px 0', borderRadius: 10,
              background: 'var(--border-color)', border: '1px solid var(--border-hover)',
              color: 'var(--text-secondary)', fontSize: 13, fontWeight: 600,
              cursor: isInCall || !phoneNumber ? 'not-allowed' : 'pointer',
              opacity: isInCall || !phoneNumber ? 0.5 : 1,
            }}
          >
            &#9003; {t('dialer.del')}
          </button>
          <button
            onClick={() => {
              if (isInCall) {
                setAmiCallActive(false);
                sendCommandMutation.mutate({ commandType: 'ATH' });
              } else if (phoneNumber) {
                setAmiCallActive(true);
                sendCommandMutation.mutate({ commandType: 'ATD', parameters: { number: phoneNumber } });
              }
            }}
            disabled={!isInCall && !phoneNumber || sendCommandMutation.isPending}
            style={{
              flex: 2, padding: '10px 0', borderRadius: 10,
              background: isInCall ? '#ef4444' : (phoneNumber && !sendCommandMutation.isPending ? '#22c55e' : '#333'),
              border: 'none',
              color: '#fff', fontSize: 16, fontWeight: 700,
              cursor: (!isInCall && !phoneNumber) || sendCommandMutation.isPending ? 'not-allowed' : 'pointer',
              opacity: (!isInCall && !phoneNumber) || sendCommandMutation.isPending ? 0.5 : 1,
              display: 'flex', alignItems: 'center', justifyContent: 'center', gap: 8,
              boxShadow: isInCall ? '0 0 20px #ef444444' : (phoneNumber ? '0 0 20px #22c55e33' : 'none'),
            }}
          >
            {isInCall ? (
              <>&#128220; Hang Up</>
            ) : (
              <>{sendCommandMutation.isPending ? '&#8987; Calling...' : <>&#128222; {t('dialer.call')}</>}</>
            )}
          </button>
          <button
            onClick={() => setPhoneNumber('')}
            disabled={isInCall || !phoneNumber}
            style={{
              flex: 1, padding: '10px 0', borderRadius: 10,
              background: 'var(--border-color)', border: '1px solid var(--border-hover)',
              color: 'var(--text-secondary)', fontSize: 13, fontWeight: 600,
              cursor: isInCall || !phoneNumber ? 'not-allowed' : 'pointer',
              opacity: isInCall || !phoneNumber ? 0.5 : 1,
            }}
          >
            {t('dialer.clear')}
          </button>
        </div>
      </div>
      
      {/* Right: Softphone for Monitoring */}
      <div style={{
        background: 'var(--bg-paper)',
        borderRadius: 16,
        padding: 0,
        boxShadow: 'none',
        flex: '1 1 300px',
        maxWidth: 380,
      }}>
        <Softphone />
      </div>
      </div>

      {/* Stats */}
      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(140px, 1fr))', gap: 12, marginBottom: 24 }}>
        <StatCard label="Total Commands" value={stats.totalCommands} color="#60a5fa" />
        <StatCard label="Commands (24h)" value={stats.commandsLast24h} color="#a78bfa" />
        <StatCard label="Successful" value={stats.successfulCommands} color="#22c55e" />
        <StatCard label="Failed" value={stats.failedCommands} color="#ef4444" />
        <StatCard label="Active Incidents" value={stats.activeIncidents} color="#f97316" />
      </div>

      {/* Tab Navigation */}
      <div style={{ display: 'flex', gap: 4, marginBottom: 24, borderBottom: '1px solid var(--border-hover)', paddingBottom: 4 }}>
        {(['overview', 'commands', 'schedule', 'recordings'] as const).map(tab => (
          <button
            key={tab}
            onClick={() => setActiveTab(tab)}
            style={{
              padding: '10px 20px',
              borderRadius: '8px 8px 0 0',
              background: activeTab === tab ? 'var(--bg-paper)' : 'transparent',
              border: 'none',
              borderBottom: activeTab === tab ? '2px solid #60a5fa' : '2px solid transparent',
              color: activeTab === tab ? '#3b82f6' : 'var(--text-secondary)',
              fontSize: 14,
              fontWeight: 500,
              cursor: 'pointer',
            }}
          >
            {tab === 'overview' ? 'Overview' : tab === 'commands' ? 'Commands' : tab === 'schedule' ? 'Schedule' : 'Recordings'}
          </button>
        ))}
      </div>

      {activeTab === 'overview' && (
      <>
      <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 24, marginBottom: 24 }}>
        {/* Device Info */}
        <div style={{
          background: 'var(--bg-paper)',
          borderRadius: 12,
          padding: 20,
          border: '1px solid var(--border-hover)',
        }}>
          <h3 style={{ color: 'var(--text-primary)', fontSize: 16, marginBottom: 16 }}>{t('device.information')}</h3>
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
        </div>

        {/* Recent Telemetry */}
        <div style={{
          background: 'var(--bg-paper)',
          borderRadius: 12,
          padding: 20,
          border: '1px solid var(--border-hover)',
        }}>
          <h3 style={{ color: 'var(--text-primary)', fontSize: 16, marginBottom: 16 }}>{t('device.recentTelemetry')}</h3>
          {recentTelemetry.length === 0 ? (
            <div style={{ color: 'var(--text-secondary)', fontSize: 13, textAlign: 'center', padding: 20 }}>
              No telemetry data yet.
            </div>
          ) : (
            <div style={{ maxHeight: 400, overflowY: 'auto' }}>
              <table style={{ width: '100%', borderCollapse: 'collapse' }}>
                <thead>
                  <tr>
                    <th style={{ textAlign: 'left', color: 'var(--text-secondary)', fontSize: 11, padding: '6px 0', borderBottom: '1px solid var(--border-hover)' }}>Stream</th>
                    <th style={{ textAlign: 'left', color: 'var(--text-secondary)', fontSize: 11, padding: '6px 0', borderBottom: '1px solid var(--border-hover)' }}>Metric</th>
                    <th style={{ textAlign: 'right', color: 'var(--text-secondary)', fontSize: 11, padding: '6px 0', borderBottom: '1px solid var(--border-hover)' }}>Value</th>
                    <th style={{ textAlign: 'right', color: 'var(--text-secondary)', fontSize: 11, padding: '6px 0', borderBottom: '1px solid var(--border-hover)' }}>Time</th>
                  </tr>
                </thead>
                <tbody>
                  {recentTelemetry.map((t: any) => (
                    <tr key={t.id}>
                      <td style={{ color: 'var(--text-primary)', fontSize: 12, padding: '6px 0', borderBottom: '1px solid var(--border-color)' }}>{t.streamName}</td>
                      <td style={{ color: 'var(--text-primary)', fontSize: 12, padding: '6px 0', borderBottom: '1px solid var(--border-color)' }}>{t.metricName}</td>
                      <td style={{ color: '#3b82f6', fontSize: 12, padding: '6px 0', borderBottom: '1px solid var(--border-color)', textAlign: 'right', fontWeight: 600 }}>
                        {t.value != null ? t.value.toFixed(1) : '-'} {t.unit}
                      </td>
                      <td style={{ color: 'var(--text-secondary)', fontSize: 11, padding: '6px 0', borderBottom: '1px solid var(--border-color)', textAlign: 'right' }}>
                        {new Date(t.timestamp).toLocaleTimeString()}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </div>
      </div>

      <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 24 }}>
        {/* Recent Commands */}
        <div style={{
          background: 'var(--bg-paper)',
          borderRadius: 12,
          padding: 20,
          border: '1px solid var(--border-hover)',
        }}>
          <h3 style={{ color: 'var(--text-primary)', fontSize: 16, marginBottom: 16 }}>{t('device.recentCommands')}</h3>
          {recentCommands.length === 0 ? (
            <div style={{ color: 'var(--text-secondary)', fontSize: 13, textAlign: 'center', padding: 20 }}>
              No commands sent yet.
            </div>
          ) : (
            <div style={{ maxHeight: 300, overflowY: 'auto' }}>
              {recentCommands.map((cmd: any) => (
                <div key={cmd.id} style={{
                  padding: '10px 0',
                  borderBottom: '1px solid var(--border-hover)',
                }}>
                  <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                    <span style={{ color: 'var(--text-primary)', fontSize: 13, fontWeight: 500 }}>{cmd.commandType}</span>
                    <span style={{
                      padding: '2px 8px', borderRadius: 8,
                      fontSize: 11, fontWeight: 500,
                      background: `${commandStatusColors[cmd.status] || 'var(--text-secondary)'}22`,
                      color: commandStatusColors[cmd.status] || 'var(--text-secondary)',
                    }}>
                      {cmd.status}
                    </span>
                  </div>
                  <div style={{ display: 'flex', justifyContent: 'space-between', marginTop: 4 }}>
                    <span style={{ color: 'var(--text-secondary)', fontSize: 11 }}>{new Date(cmd.sentAt).toLocaleString()}</span>
                    {cmd.executionTime && (
                      <span style={{ color: 'var(--text-secondary)', fontSize: 11 }}>
                        {(cmd.executionTime.totalSeconds || 0).toFixed(1)}s
                      </span>
                    )}
                  </div>
                  {cmd.errorMessage && (
                    <div style={{ color: '#ef4444', fontSize: 11, marginTop: 4 }}>{cmd.errorMessage}</div>
                  )}
                </div>
              ))}
            </div>
          )}
        </div>

        {/* Active Incidents */}
        <div style={{
          background: 'var(--bg-paper)',
          borderRadius: 12,
          padding: 20,
          border: '1px solid var(--border-hover)',
        }}>
          <h3 style={{ color: 'var(--text-primary)', fontSize: 16, marginBottom: 16 }}>Active Incidents</h3>
          {activeIncidents.length === 0 ? (
            <div style={{ color: 'var(--text-secondary)', fontSize: 13, textAlign: 'center', padding: 20 }}>
              No active incidents.
            </div>
          ) : (
            <div style={{ maxHeight: 300, overflowY: 'auto' }}>
              {activeIncidents.map((inc: any) => (
                <div key={inc.id} style={{
                  padding: '10px 0',
                  borderBottom: '1px solid var(--border-hover)',
                }}>
                  <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                    <span style={{ color: 'var(--text-primary)', fontSize: 13, fontWeight: 500 }}>{inc.title}</span>
                    <span style={{
                      padding: '2px 8px', borderRadius: 8,
                      fontSize: 11, fontWeight: 600,
                      background: inc.severity === 'Critical' ? '#7f1d1d' :
                        inc.severity === 'High' ? '#92400e' :
                        inc.severity === 'Medium' ? '#854d0e' : 'var(--bg-surface)',
                      color: inc.severity === 'Critical' ? '#fca5a5' :
                        inc.severity === 'High' ? '#fcd34d' :
                        inc.severity === 'Medium' ? '#fde047' : '#93c5fd',
                    }}>
                      {inc.severity}
                    </span>
                  </div>
                  <div style={{ color: 'var(--text-secondary)', fontSize: 12, marginTop: 4 }}>{inc.description}</div>
                  <div style={{ color: '#666688', fontSize: 11, marginTop: 4 }}>
                    {new Date(inc.createdAt).toLocaleString()}
                  </div>
                </div>
              ))}
            </div>
          )}
        </div>
      </div>
      </>
      )}

      {activeTab === 'commands' && (
        <CommandsTab deviceId={id || ''} canExecute={canCommand} />
      )}

      {activeTab === 'schedule' && (
        <div style={{ maxWidth: 800 }}>
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 20 }}>
            <h3 style={{ color: 'var(--text-primary)', fontSize: 18, fontWeight: 600 }}>Scheduled Calls</h3>
            {canUpdate && (
              <button
                onClick={() => setShowScheduleForm(!showScheduleForm)}
                style={{
                  padding: '8px 16px', borderRadius: 8,
                  background: '#3b82f6', border: 'none',
                  color: '#fff', fontSize: 13, fontWeight: 600,
                  cursor: 'pointer',
                }}
              >
                {showScheduleForm ? 'Cancel' : '+ New Schedule'}
              </button>
            )}
          </div>

          {showScheduleForm && (
            <div style={{
              background: 'var(--bg-paper)', borderRadius: 12, padding: 20,
              border: '1px solid var(--border-hover)', marginBottom: 20,
            }}>
              <h4 style={{ color: 'var(--text-primary)', fontSize: 15, marginBottom: 16 }}>New Schedule</h4>
              <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 12 }}>
                <div>
                  <label style={{ color: 'var(--text-secondary)', fontSize: 12, display: 'block', marginBottom: 4 }}>Name</label>
                  <input value={scheduleForm.name} onChange={e => setScheduleForm(p => ({...p, name: e.target.value}))}
                    style={{ width: '100%', padding: '8px 12px', borderRadius: 8, background: 'var(--bg-default)', border: '1px solid var(--border-hover)', color: 'var(--text-primary)', fontSize: 13, outline: 'none' }} />
                </div>
                <div>
                  <label style={{ color: 'var(--text-secondary)', fontSize: 12, display: 'block', marginBottom: 4 }}>Phone Number</label>
                  <input value={scheduleForm.phoneNumber} onChange={e => setScheduleForm(p => ({...p, phoneNumber: e.target.value}))}
                    style={{ width: '100%', padding: '8px 12px', borderRadius: 8, background: 'var(--bg-default)', border: '1px solid var(--border-hover)', color: 'var(--text-primary)', fontSize: 13, outline: 'none' }} />
                </div>
                <div>
                  <label style={{ color: 'var(--text-secondary)', fontSize: 12, display: 'block', marginBottom: 4 }}>Start Date</label>
                  <input type="date" value={scheduleForm.startDate} onChange={e => setScheduleForm(p => ({...p, startDate: e.target.value}))}
                    style={{ width: '100%', padding: '8px 12px', borderRadius: 8, background: 'var(--bg-default)', border: '1px solid var(--border-hover)', color: 'var(--text-primary)', fontSize: 13, outline: 'none' }} />
                </div>
                <div>
                  <label style={{ color: 'var(--text-secondary)', fontSize: 12, display: 'block', marginBottom: 4 }}>End Date</label>
                  <input type="date" value={scheduleForm.endDate} onChange={e => setScheduleForm(p => ({...p, endDate: e.target.value}))}
                    style={{ width: '100%', padding: '8px 12px', borderRadius: 8, background: 'var(--bg-default)', border: '1px solid var(--border-hover)', color: 'var(--text-primary)', fontSize: 13, outline: 'none' }} />
                </div>
                <div>
                  <label style={{ color: 'var(--text-secondary)', fontSize: 12, display: 'block', marginBottom: 4 }}>Call Duration (seconds)</label>
                  <input type="number" value={scheduleForm.callDurationSeconds} onChange={e => setScheduleForm(p => ({...p, callDurationSeconds: parseInt(e.target.value) || 300}))}
                    style={{ width: '100%', padding: '8px 12px', borderRadius: 8, background: 'var(--bg-default)', border: '1px solid var(--border-hover)', color: 'var(--text-primary)', fontSize: 13, outline: 'none' }} />
                </div>
                <div>
                  <label style={{ color: 'var(--text-secondary)', fontSize: 12, display: 'block', marginBottom: 4 }}>Rest Duration (seconds)</label>
                  <input type="number" value={scheduleForm.restDurationSeconds} onChange={e => setScheduleForm(p => ({...p, restDurationSeconds: parseInt(e.target.value) || 300}))}
                    style={{ width: '100%', padding: '8px 12px', borderRadius: 8, background: 'var(--bg-default)', border: '1px solid var(--border-hover)', color: 'var(--text-primary)', fontSize: 13, outline: 'none' }} />
                </div>
                <div>
                  <label style={{ color: 'var(--text-secondary)', fontSize: 12, display: 'block', marginBottom: 4 }}>Start Time (optional)</label>
                  <input type="time" value={scheduleForm.dayStartTime} onChange={e => setScheduleForm(p => ({...p, dayStartTime: e.target.value}))}
                    style={{ width: '100%', padding: '8px 12px', borderRadius: 8, background: 'var(--bg-default)', border: '1px solid var(--border-hover)', color: 'var(--text-primary)', fontSize: 13, outline: 'none' }} />
                </div>
                <div>
                  <label style={{ color: 'var(--text-secondary)', fontSize: 12, display: 'block', marginBottom: 4 }}>End Time (optional)</label>
                  <input type="time" value={scheduleForm.dayEndTime} onChange={e => setScheduleForm(p => ({...p, dayEndTime: e.target.value}))}
                    style={{ width: '100%', padding: '8px 12px', borderRadius: 8, background: 'var(--bg-default)', border: '1px solid var(--border-hover)', color: 'var(--text-primary)', fontSize: 13, outline: 'none' }} />
                </div>
              </div>

              <div style={{ marginTop: 12 }}>
                <label style={{ color: 'var(--text-secondary)', fontSize: 12, display: 'block', marginBottom: 8 }}>Active Days</label>
                <div style={{ display: 'flex', gap: 6 }}>
                  {['Mon','Tue','Wed','Thu','Fri','Sat','Sun'].map(day => (
                    <button key={day}
                      onClick={() => setScheduleForm(p => ({
                        ...p,
                        activeDays: p.activeDays.includes(day) ? p.activeDays.filter(d => d !== day) : [...p.activeDays, day]
                      }))}
                      style={{
                        padding: '6px 10px', borderRadius: 6,
                        background: scheduleForm.activeDays.includes(day) ? '#3b82f6' : 'var(--bg-default)',
                        border: `1px solid ${scheduleForm.activeDays.includes(day) ? '#3b82f6' : 'var(--border-color)'}`,
                        color: scheduleForm.activeDays.includes(day) ? '#fff' : 'var(--text-secondary)',
                        fontSize: 11, fontWeight: 600, cursor: 'pointer',
                      }}>
                      {day}
                    </button>
                  ))}
                </div>
              </div>

              <button
                onClick={() => createScheduleMutation.mutate()}
                disabled={createScheduleMutation.isPending}
                style={{
                  marginTop: 16, padding: '10px 24px', borderRadius: 8,
                  background: '#22c55e', border: 'none',
                  color: '#fff', fontSize: 14, fontWeight: 600,
                  cursor: 'pointer', opacity: createScheduleMutation.isPending ? 0.7 : 1,
                }}>
                {createScheduleMutation.isPending ? 'Creating...' : 'Create & Start Schedule'}
              </button>
            </div>
          )}

          {schedules.length === 0 ? (
            <div style={{ color: 'var(--text-secondary)', fontSize: 14, textAlign: 'center', padding: 40, background: 'var(--bg-paper)', borderRadius: 12, border: '1px solid var(--border-hover)' }}>
              No schedules configured. Create one to automate calls.
            </div>
          ) : (
            <div style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
              {(schedules as any[]).map((s: any) => (
                <div key={s.id} style={{
                  background: 'var(--bg-paper)', borderRadius: 12, padding: 16,
                  border: `1px solid ${s.isEnabled ? '#22c55e44' : 'var(--border-color)'}`,
                }}>
                  <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 8 }}>
                    <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
                      <span style={{
                        padding: '3px 10px', borderRadius: 12, fontSize: 11, fontWeight: 600,
                        background: s.isEnabled ? 'var(--success-bg)' : 'var(--disabled-bg)',
                        color: s.isEnabled ? '#22c55e' : 'var(--text-secondary)',
                      }}>
                        {s.isEnabled ? 'ACTIVE' : 'PAUSED'}
                      </span>
                      <span style={{ color: 'var(--text-primary)', fontSize: 14, fontWeight: 600 }}>{s.name}</span>
                      <span style={{ color: 'var(--text-secondary)', fontSize: 12 }}>{s.phoneNumber}</span>
                    </div>
                    <div style={{ display: 'flex', gap: 6 }}>
                      <button onClick={() => toggleScheduleMutation.mutate(s.id)}
                        style={{
                          padding: '5px 12px', borderRadius: 6,
                          background: s.isEnabled ? 'var(--warning-bg)' : 'var(--success-bg)',
                          border: `1px solid ${s.isEnabled ? '#eab308' : '#22c55e'}`,
                          color: s.isEnabled ? '#eab308' : '#22c55e',
                          fontSize: 11, fontWeight: 600, cursor: 'pointer',
                        }}>
                        {s.isEnabled ? 'Pause' : 'Resume'}
                      </button>
                      {canDelete && (
                        <button onClick={() => { if (confirm('Delete this schedule?')) deleteScheduleMutation.mutate(s.id); }}
                          style={{
                            padding: '5px 12px', borderRadius: 6,
                            background: 'var(--error-bg)', border: '1px solid #ef4444',
                            color: '#ef4444', fontSize: 11, fontWeight: 600, cursor: 'pointer',
                          }}>
                        Delete
                      </button>
                      )}
                    </div>
                  </div>
                  <div style={{ display: 'grid', gridTemplateColumns: 'repeat(4, 1fr)', gap: 8, marginTop: 8 }}>
                    <div style={{ fontSize: 12 }}>
                      <span style={{ color: 'var(--text-secondary)' }}>Period: </span>
                      <span style={{ color: 'var(--text-primary)' }}>{s.startDate?.split('T')[0]} → {s.endDate?.split('T')[0]}</span>
                    </div>
                    <div style={{ fontSize: 12 }}>
                      <span style={{ color: 'var(--text-secondary)' }}>Call: </span>
                      <span style={{ color: 'var(--text-primary)' }}>{Math.floor(s.callDurationSeconds / 60)}m</span>
                    </div>
                    <div style={{ fontSize: 12 }}>
                      <span style={{ color: 'var(--text-secondary)' }}>Rest: </span>
                      <span style={{ color: 'var(--text-primary)' }}>{Math.floor(s.restDurationSeconds / 60)}m</span>
                    </div>
                    <div style={{ fontSize: 12 }}>
                      <span style={{ color: 'var(--text-secondary)' }}>Calls: </span>
                      <span style={{ color: 'var(--text-primary)' }}>{s.totalCalls} ({s.totalCallMinutes}m total)</span>
                    </div>
                  </div>
                  <div style={{ fontSize: 11, color: '#666688', marginTop: 6 }}>
                    Days: {s.activeDays}
                    {s.dayStartTime && s.dayEndTime && <> | Hours: {s.dayStartTime} - {s.dayEndTime}</>}
                    {s.nextCallAt && <> | Next: {new Date(s.nextCallAt).toLocaleString()}</>}
                  </div>
                </div>
              ))}
            </div>
          )}
        </div>
      )}

      {activeTab === 'recordings' && (
        <div style={{ maxWidth: 800 }}>
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 20 }}>
            <h3 style={{ color: 'var(--text-primary)', fontSize: 18, fontWeight: 600 }}>Call Recordings</h3>
            <span style={{ color: 'var(--text-secondary)', fontSize: 13 }}>{(recordings as any[]).length} recordings</span>
          </div>

          {(recordings as any[]).length === 0 ? (
            <div style={{ color: 'var(--text-secondary)', fontSize: 14, textAlign: 'center', padding: 40, background: 'var(--bg-paper)', borderRadius: 12, border: '1px solid var(--border-hover)' }}>
              <div style={{ fontSize: 32, marginBottom: 12 }}>&#127908;</div>
              No recordings yet. Recordings are captured automatically when Asterisk records calls through the Inmarsat trunk.
              <div style={{ fontSize: 12, marginTop: 8, color: '#666688' }}>
                Configure MixMonitor on Asterisk to enable automatic recording.
              </div>
            </div>
          ) : (
            <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
              {(recordings as any[]).map((rec: any) => (
                <div key={rec.id} style={{
                  background: 'var(--bg-paper)', borderRadius: 12, padding: 16,
                  border: `1px solid ${rec.status === 'Recording' ? '#22c55e44' : 'var(--border-color)'}`,
                }}>
                  <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 10 }}>
                    <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
                      <span style={{
                        padding: '3px 10px', borderRadius: 12, fontSize: 11, fontWeight: 600,
                        background: rec.status === 'Completed' ? 'var(--success-bg)' : rec.status === 'Recording' ? 'var(--warning-bg)' : 'var(--error-bg)',
                        color: rec.status === 'Completed' ? '#22c55e' : rec.status === 'Recording' ? '#eab308' : '#ef4444',
                      }}>
                        {rec.status}
                      </span>
                      <span style={{ color: 'var(--text-primary)', fontSize: 14, fontWeight: 600 }}>{rec.phoneNumber}</span>
                      <span style={{ color: 'var(--text-secondary)', fontSize: 12 }}>{rec.direction}</span>
                    </div>
                    <div style={{ display: 'flex', gap: 6 }}>
                      {rec.status === 'Completed' && (
                        <AudioPlayerWithControls src={api.getRecordingAudioUrl(rec.id)} />
                      )}
                      {rec.maxBer !== undefined && rec.maxBer !== null && (
                        <div style={{
                          display: 'flex', alignItems: 'center', justifyContent: 'center',
                          padding: '0 12px', borderRadius: 6,
                          background: rec.maxBer === 0 ? 'var(--success-bg)' : rec.maxBer < 5 ? 'var(--warning-bg)' : 'var(--error-bg)',
                          border: `1px solid ${rec.maxBer === 0 ? '#22c55e' : rec.maxBer < 5 ? '#eab308' : '#ef4444'}`,
                          color: rec.maxBer === 0 ? '#22c55e' : rec.maxBer < 5 ? '#eab308' : '#ef4444',
                          fontWeight: 700, fontSize: 13, height: 32,
                        }}>
                          Max BER: {rec.maxBer}
                        </div>
                      )}
                    </div>
                  </div>
                  <div style={{ display: 'grid', gridTemplateColumns: 'repeat(4, 1fr)', gap: 8, marginTop: 8 }}>
                    <div style={{ fontSize: 12 }}>
                      <span style={{ color: 'var(--text-secondary)' }}>Date: </span>
                      <span style={{ color: 'var(--text-primary)' }}>{new Date(rec.startedAt).toLocaleString()}</span>
                    </div>
                    <div style={{ fontSize: 12 }}>
                      <span style={{ color: 'var(--text-secondary)' }}>Duration: </span>
                      <span style={{ color: 'var(--text-primary)' }}>
                        {rec.durationSeconds ? `${Math.floor(rec.durationSeconds / 60)}m ${rec.durationSeconds % 60}s` : '-'}
                      </span>
                    </div>
                    <div style={{ fontSize: 12 }}>
                      <span style={{ color: 'var(--text-secondary)' }}>Size: </span>
                      <span style={{ color: 'var(--text-primary)' }}>
                        {rec.fileSizeBytes > 0 ? `${(rec.fileSizeBytes / 1024).toFixed(1)} KB` : '-'}
                      </span>
                    </div>
                    <div style={{ fontSize: 12 }}>
                      <span style={{ color: 'var(--text-secondary)' }}>Channel: </span>
                      <span style={{ color: 'var(--text-primary)', fontFamily: 'monospace', fontSize: 11 }}>
                        {rec.asteriskChannel || '-'}
                      </span>
                    </div>
                  </div>
                </div>
              ))}
            </div>
          )}
        </div>
      )}
      <ConfirmModal
        open={confirmOpen}
        title={t("devices.delete")}
        content={`Are you sure you want to delete device "${device.deviceName}"? This action cannot be undone.`}
        confirmText={t("devices.delete")}
        cancelText={t("rules.cancel")}
        confirmColor="error"
        onConfirm={confirmDelete}
        onCancel={() => setConfirmOpen(false)}
      />
    </div>
  );
}
