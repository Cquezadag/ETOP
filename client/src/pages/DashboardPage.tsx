import React from 'react';
import { useNavigate } from 'react-router-dom';
import { useDashboardSummary, useAlerts, useAlertStats, useAcknowledgeAlert, useResolveAlert } from '../hooks/useDashboard';

function DeviceStatusCard({ label, value, color, icon }: { label: string; value: number; color: string; icon: string }) {
  return (
    <div style={{
      background: '#1a1a2e',
      borderRadius: 12,
      padding: '20px 24px',
      border: '1px solid #2a2a4a',
      minWidth: 160,
      flex: 1,
    }}>
      <div style={{ display: 'flex', alignItems: 'center', gap: 8, marginBottom: 8 }}>
        <span style={{ fontSize: 18 }}>{icon}</span>
        <span style={{ fontSize: 13, color: '#8888aa' }}>{label}</span>
      </div>
      <div style={{ fontSize: 36, fontWeight: 700, color }}>{value}</div>
    </div>
  );
}

function AlertStatsCard({ label, value, color }: { label: string; value: number; color: string }) {
  return (
    <div style={{
      background: '#1a1a2e',
      borderRadius: 10,
      padding: '12px 16px',
      border: '1px solid #2a2a4a',
      textAlign: 'center',
      flex: 1,
    }}>
      <div style={{ fontSize: 24, fontWeight: 700, color }}>{value}</div>
      <div style={{ fontSize: 11, color: '#8888aa', marginTop: 4 }}>{label}</div>
    </div>
  );
}

function SignalBar({ rssi }: { rssi: number }) {
  const level = rssi >= 20 ? 'Excellent' : rssi >= 15 ? 'Good' : rssi >= 10 ? 'Fair' : rssi >= 5 ? 'Poor' : 'No Signal';
  const color = rssi >= 20 ? '#22c55e' : rssi >= 15 ? '#84cc16' : rssi >= 10 ? '#eab308' : rssi >= 5 ? '#f97316' : '#ef4444';
  const bars = Math.min(5, Math.max(1, Math.ceil(rssi / 5)));

  return (
    <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
      <div style={{ display: 'flex', gap: 3, alignItems: 'flex-end', height: 20 }}>
        {[1, 2, 3, 4, 5].map(i => (
          <div key={i} style={{
            width: 5,
            height: `${(i / 5) * 100}%`,
            borderRadius: 2,
            background: i <= bars ? color : '#2a2a4a',
          }} />
        ))}
      </div>
      <span style={{ fontSize: 12, color }}>{rssi} dBm ({level})</span>
    </div>
  );
}

function severityColor(severity: string) {
  switch (severity) {
    case 'Critical': return '#ef4444';
    case 'High': return '#f97316';
    case 'Medium': return '#eab308';
    case 'Low': return '#22c55e';
    default: return '#8888aa';
  }
}

function severityBg(severity: string) {
  switch (severity) {
    case 'Critical': return '#7f1d1d';
    case 'High': return '#92400e';
    case 'Medium': return '#854d0e';
    case 'Low': return '#1e3a5f';
    default: return '#1a1a3a';
  }
}

export default function DashboardPage() {
  const navigate = useNavigate();
  const { data: summary, isLoading: summaryLoading } = useDashboardSummary();
  const { data: alerts, isLoading: alertsLoading } = useAlerts();
  const { data: stats } = useAlertStats();
  const acknowledgeAlert = useAcknowledgeAlert();
  const resolveAlert = useResolveAlert();

  if (summaryLoading) return <div style={{ color: '#8888aa', padding: 24 }}>Loading NOC dashboard...</div>;

  return (
    <div style={{ padding: 24, maxWidth: 1400 }}>
      <h1 style={{ fontSize: 22, fontWeight: 700, color: '#e0e0ff', margin: '0 0 20px' }}>NOC Dashboard</h1>

      {/* Device Status Summary */}
      <div style={{ display: 'flex', gap: 16, marginBottom: 24, flexWrap: 'wrap' }}>
        <DeviceStatusCard label="Total Devices" value={summary?.totalDevices ?? 0} color="#60a5fa" icon="📡" />
        <DeviceStatusCard label="Online" value={summary?.onlineDevices ?? 0} color="#22c55e" icon="🟢" />
        <DeviceStatusCard label="Warning" value={summary?.warningDevices ?? 0} color="#eab308" icon="🟡" />
        <DeviceStatusCard label="Offline" value={summary?.offlineDevices ?? 0} color="#ef4444" icon="🔴" />
        <DeviceStatusCard label="Maintenance" value={summary?.maintenanceDevices ?? 0} color="#f97316" icon="🔧" />
      </div>

      <div style={{ display: 'grid', gridTemplateColumns: '2fr 1fr', gap: 24, marginBottom: 24 }}>
        {/* Active Alerts Panel */}
        <div style={{
          background: '#1a1a2e',
          borderRadius: 12,
          padding: 20,
          border: '1px solid #2a2a4a',
        }}>
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 16 }}>
            <h3 style={{ color: '#c0c0e0', fontSize: 16, margin: 0 }}>Active Alerts</h3>
            {stats && (
              <span style={{ fontSize: 12, color: '#8888aa' }}>
                {stats.totalActive} active
              </span>
            )}
          </div>

          {/* Alert Stats Bar */}
          {stats && stats.totalActive > 0 && (
            <div style={{ display: 'flex', gap: 8, marginBottom: 16 }}>
              <AlertStatsCard label="Critical" value={stats.criticalCount} color="#ef4444" />
              <AlertStatsCard label="High" value={stats.highCount} color="#f97316" />
              <AlertStatsCard label="Medium" value={stats.mediumCount} color="#eab308" />
              <AlertStatsCard label="Low" value={stats.lowCount} color="#22c55e" />
            </div>
          )}

          {alertsLoading ? (
            <div style={{ color: '#8888aa', fontSize: 13 }}>Loading alerts...</div>
          ) : !alerts || alerts.length === 0 ? (
            <div style={{ color: '#8888aa', fontSize: 13, textAlign: 'center', padding: 20 }}>
              No active alerts. All systems operational.
            </div>
          ) : (
            <div style={{ maxHeight: 400, overflowY: 'auto' }}>
              {alerts.slice(0, 20).map(alert => (
                <div key={alert.id} style={{
                  display: 'flex',
                  justifyContent: 'space-between',
                  alignItems: 'center',
                  padding: '10px 0',
                  borderBottom: '1px solid #2a2a4a',
                }}>
                  <div style={{ flex: 1 }}>
                    <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
                      <span style={{
                        padding: '2px 8px', borderRadius: 6,
                        fontSize: 11, fontWeight: 600,
                        background: severityBg(alert.severity),
                        color: severityColor(alert.severity),
                      }}>
                        {alert.severity}
                      </span>
                      <span style={{ color: '#e0e0ff', fontSize: 13, fontWeight: 500 }}>{alert.title}</span>
                    </div>
                    <div style={{ color: '#8888aa', fontSize: 12, marginTop: 4 }}>{alert.description}</div>
                    <div style={{ color: '#666688', fontSize: 11, marginTop: 2 }}>
                      {new Date(alert.createdAt).toLocaleString()}
                    </div>
                  </div>
                  <div style={{ display: 'flex', gap: 6, marginLeft: 12 }}>
                    <button
                      onClick={() => navigate(`/devices/${alert.deviceId}`)}
                      style={{
                        padding: '4px 10px', borderRadius: 6,
                        background: '#1a1a3a', border: '1px solid #2a2a4a',
                        color: '#60a5fa', fontSize: 11, cursor: 'pointer',
                      }}
                    >Device</button>
                    {alert.status === 'Open' && (
                      <button
                        onClick={() => acknowledgeAlert.mutate(alert.id)}
                        style={{
                          padding: '4px 10px', borderRadius: 6,
                          background: '#1a1a3a', border: '1px solid #2a2a4a',
                          color: '#eab308', fontSize: 11, cursor: 'pointer',
                        }}
                      >Ack</button>
                    )}
                    <button
                      onClick={() => resolveAlert.mutate({ id: alert.id, resolution: 'Resolved from NOC' })}
                      style={{
                        padding: '4px 10px', borderRadius: 6,
                        background: '#1a1a3a', border: '1px solid #2a2a4a',
                        color: '#22c55e', fontSize: 11, cursor: 'pointer',
                      }}
                    >Resolve</button>
                  </div>
                </div>
              ))}
            </div>
          )}
        </div>

        {/* Signal Quality Panel */}
        <div style={{
          background: '#1a1a2e',
          borderRadius: 12,
          padding: 20,
          border: '1px solid #2a2a4a',
        }}>
          <h3 style={{ color: '#c0c0e0', fontSize: 16, marginBottom: 16 }}>Signal Quality</h3>
          {summary?.latestTelemetry && summary.latestTelemetry.filter(t => t.metricName === 'rssi').length > 0 ? (
            <div>
              {summary.latestTelemetry
                .filter(t => t.metricName === 'rssi')
                .map(t => (
                  <div key={`${t.deviceId}-${t.streamName}`} style={{
                    display: 'flex',
                    justifyContent: 'space-between',
                    alignItems: 'center',
                    padding: '8px 0',
                    borderBottom: '1px solid #2a2a4a',
                  }}>
                    <button
                      onClick={() => navigate(`/devices/${t.deviceId}`)}
                      style={{
                        background: 'none', border: 'none',
                        color: '#60a5fa', fontSize: 12, cursor: 'pointer',
                        textDecoration: 'underline', padding: 0, textAlign: 'left',
                      }}
                    >
                      {t.deviceId.substring(0, 8)}...
                    </button>
                    <SignalBar rssi={t.latestValue} />
                  </div>
                ))}
            </div>
          ) : (
            <div style={{ color: '#8888aa', fontSize: 13, textAlign: 'center', padding: 20 }}>
              No signal data available
            </div>
          )}
        </div>
      </div>

      {/* Recent Events Timeline */}
      {summary?.recentEvents && summary.recentEvents.length > 0 && (
        <div style={{
          background: '#1a1a2e',
          borderRadius: 12,
          padding: 20,
          border: '1px solid #2a2a4a',
        }}>
          <h3 style={{ color: '#c0c0e0', fontSize: 16, marginBottom: 16 }}>Recent Events</h3>
          <div style={{ position: 'relative', paddingLeft: 20 }}>
            <div style={{
              position: 'absolute', left: 6, top: 0, bottom: 0,
              width: 2, background: '#2a2a4a',
            }} />
            {summary.recentEvents.slice(0, 10).map((evt, i) => (
              <div key={i} style={{ position: 'relative', marginBottom: 16, paddingLeft: 16 }}>
                <div style={{
                  position: 'absolute', left: -17, top: 6,
                  width: 10, height: 10, borderRadius: '50%',
                  background: severityColor(evt.severity),
                }} />
                <div style={{ color: '#e0e0ff', fontSize: 13, fontWeight: 600 }}>{evt.message}</div>
                <div style={{ color: '#8888aa', fontSize: 12 }}>
                  {evt.eventType} - {new Date(evt.occurredAt).toLocaleString()}
                </div>
              </div>
            ))}
          </div>
        </div>
      )}
    </div>
  );
}
