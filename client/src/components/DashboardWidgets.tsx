import React from 'react';
import { useNavigate } from 'react-router-dom';
import { useDashboardSummary, useActiveIncidents } from '../hooks/useDashboard';

function StatusCard({ label, value, color }: { label: string; value: number | string; color: string }) {
  return (
    <div style={{
      background: 'var(--bg-paper)',
      borderRadius: 12,
      padding: '20px 24px',
      border: '1px solid var(--border-color)',
      minWidth: 180,
    }}>
      <div style={{ fontSize: 13, color: 'var(--text-secondary)', marginBottom: 8 }}>{label}</div>
      <div style={{ fontSize: 32, fontWeight: 700, color }}>{value}</div>
    </div>
  );
}

function SignalBar({ rssi }: { rssi: number }) {
  const level = rssi >= 20 ? 'Excellent' : rssi >= 15 ? 'Good' : rssi >= 10 ? 'Fair' : rssi >= 5 ? 'Poor' : 'No Signal';
  const color = rssi >= 20 ? '#22c55e' : rssi >= 15 ? '#84cc16' : rssi >= 10 ? '#eab308' : rssi >= 5 ? '#f97316' : '#ef4444';
  const bars = Math.min(5, Math.max(1, Math.ceil(rssi / 5)));

  return (
    <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
      <div style={{ display: 'flex', gap: 3, alignItems: 'flex-end', height: 24 }}>
        {[1, 2, 3, 4, 5].map(i => (
          <div key={i} style={{
            width: 6,
            height: `${(i / 5) * 100}%`,
            borderRadius: 2,
            background: i <= bars ? color : 'var(--border-color)',
          }} />
        ))}
      </div>
      <span style={{ fontSize: 13, color }}>{rssi} dBm ({level})</span>
    </div>
  );
}

export function DashboardSummaryWidget() {
  const navigate = useNavigate();
  const { data, isLoading, error } = useDashboardSummary();
  const { data: incidents } = useActiveIncidents();

  if (isLoading) return <div style={{ color: 'var(--text-secondary)', padding: 24 }}>Loading dashboard...</div>;
  if (error) return <div style={{ color: '#ef4444', padding: 24 }}>Error loading dashboard</div>;
  if (!data) return null;

  return (
    <div>
      <h2 style={{ color: 'var(--text-primary)', fontSize: 20, marginBottom: 20 }}>Dashboard Overview</h2>

      <div style={{ display: 'flex', gap: 16, marginBottom: 24, flexWrap: 'wrap' }}>
        <StatusCard label="Total Devices" value={data.totalDevices} color="#60a5fa" />
        <StatusCard label="Online" value={data.onlineDevices} color="#22c55e" />
        <StatusCard label="Offline" value={data.offlineDevices} color="#ef4444" />
        <StatusCard label="Active Incidents" value={data.activeIncidents} color="#f97316" />
      </div>

      {data.latestTelemetry && data.latestTelemetry.length > 0 && (
        <div style={{ marginBottom: 24 }}>
          <h3 style={{ color: 'var(--text-primary)', fontSize: 16, marginBottom: 12 }}>Signal Quality</h3>
          <div style={{
            background: 'var(--bg-paper)',
            borderRadius: 12,
            padding: 20,
            border: '1px solid var(--border-color)',
          }}>
            {data.latestTelemetry
              .filter(t => t.metricName === 'rssi')
              .map(t => (
                <div key={`${t.deviceId}-${t.streamName}`} style={{
                  display: 'flex',
                  justifyContent: 'space-between',
                  alignItems: 'center',
                  padding: '8px 0',
                  borderBottom: '1px solid var(--border-color)',
                }}>
                  <button
                    onClick={() => navigate(`/devices/${t.deviceId}`)}
                    style={{
                      background: 'none', border: 'none',
                      color: '#60a5fa', fontSize: 14, cursor: 'pointer',
                      textDecoration: 'underline', padding: 0, textAlign: 'left',
                    }}
                  >
                    Device {t.deviceId.substring(0, 8)}...
                  </button>
                  <SignalBar rssi={t.latestValue} />
                </div>
              ))}
            {data.latestTelemetry.filter(t => t.metricName === 'rssi').length === 0 && (
              <div style={{ color: 'var(--text-secondary)', fontSize: 14 }}>No signal data available</div>
            )}
          </div>
        </div>
      )}

      {incidents && incidents.length > 0 && (
        <div>
          <h3 style={{ color: 'var(--text-primary)', fontSize: 16, marginBottom: 12 }}>Active Incidents</h3>
          <div style={{
            background: 'var(--bg-paper)',
            borderRadius: 12,
            padding: 20,
            border: '1px solid var(--border-color)',
          }}>
            {incidents.map(inc => (
              <div key={inc.id} style={{
                display: 'flex',
                justifyContent: 'space-between',
                alignItems: 'center',
                padding: '10px 0',
                borderBottom: '1px solid var(--border-color)',
              }}>
                <div>
                  <div style={{ color: 'var(--text-primary)', fontSize: 14, fontWeight: 600 }}>{inc.title}</div>
                  <div style={{ color: 'var(--text-secondary)', fontSize: 12 }}>{inc.description}</div>
                </div>
                <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
                  <button
                    onClick={() => navigate(`/devices/${inc.deviceId}`)}
                    style={{
                      padding: '4px 10px', borderRadius: 6,
                      background: 'var(--bg-surface)', border: '1px solid var(--border-color)',
                      color: '#60a5fa', fontSize: 11, cursor: 'pointer',
                    }}
                  >View Device</button>
                  <span style={{
                    padding: '4px 10px',
                    borderRadius: 6,
                    fontSize: 12,
                    fontWeight: 600,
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
              </div>
            ))}
          </div>
        </div>
      )}
    </div>
  );
}

export function TelemetryChartWidget({ deviceId }: { deviceId: string }) {
  const navigate = useNavigate();
  const { data, isLoading } = useDashboardSummary();

  if (isLoading || !data) return null;

  const telemetry = data.latestTelemetry || [];

  return (
    <div style={{
      background: 'var(--bg-paper)',
      borderRadius: 12,
      padding: 20,
      border: '1px solid var(--border-color)',
    }}>
      <h3 style={{ color: 'var(--text-primary)', fontSize: 16, marginBottom: 16 }}>Latest Telemetry</h3>
      <table style={{ width: '100%', borderCollapse: 'collapse' }}>
        <thead>
          <tr>
            <th style={{ textAlign: 'left', color: 'var(--text-secondary)', fontSize: 12, padding: '8px 0', borderBottom: '1px solid var(--border-color)' }}>Stream</th>
            <th style={{ textAlign: 'left', color: 'var(--text-secondary)', fontSize: 12, padding: '8px 0', borderBottom: '1px solid var(--border-color)' }}>Metric</th>
            <th style={{ textAlign: 'right', color: 'var(--text-secondary)', fontSize: 12, padding: '8px 0', borderBottom: '1px solid var(--border-color)' }}>Value</th>
            <th style={{ textAlign: 'right', color: 'var(--text-secondary)', fontSize: 12, padding: '8px 0', borderBottom: '1px solid var(--border-color)' }}>Device</th>
          </tr>
        </thead>
        <tbody>
          {telemetry.map((t, i) => (
            <tr key={i}>
              <td style={{ color: 'var(--text-primary)', fontSize: 13, padding: '8px 0', borderBottom: '1px solid #1e1e3a' }}>{t.streamName}</td>
              <td style={{ color: 'var(--text-primary)', fontSize: 13, padding: '8px 0', borderBottom: '1px solid #1e1e3a' }}>{t.metricName}</td>
              <td style={{ color: '#60a5fa', fontSize: 13, padding: '8px 0', borderBottom: '1px solid #1e1e3a', textAlign: 'right', fontWeight: 600 }}>
                {t.latestValue != null ? t.latestValue.toFixed(1) : '-'}
              </td>
              <td style={{ padding: '8px 0', borderBottom: '1px solid #1e1e3a', textAlign: 'right' }}>
                <button
                  onClick={() => navigate(`/devices/${t.deviceId}`)}
                  style={{
                    background: 'none', border: 'none',
                    color: '#60a5fa', fontSize: 12, cursor: 'pointer',
                    textDecoration: 'underline', padding: 0,
                  }}
                >View</button>
              </td>
            </tr>
          ))}
          {telemetry.length === 0 && (
            <tr>
              <td colSpan={4} style={{ color: 'var(--text-secondary)', fontSize: 13, padding: '16px 0', textAlign: 'center' }}>
                No telemetry data yet. Connect a device to start receiving data.
              </td>
            </tr>
          )}
        </tbody>
      </table>
    </div>
  );
}

export function EventsTimelineWidget() {
  const { data } = useDashboardSummary();

  if (!data) return null;

  const events = data.recentEvents || [];

  return (
    <div style={{
      background: 'var(--bg-paper)',
      borderRadius: 12,
      padding: 20,
      border: '1px solid var(--border-color)',
    }}>
      <h3 style={{ color: 'var(--text-primary)', fontSize: 16, marginBottom: 16 }}>Recent Events</h3>
      {events.length === 0 ? (
        <div style={{ color: 'var(--text-secondary)', fontSize: 14, padding: '16px 0', textAlign: 'center' }}>
          No events recorded yet. Events appear as devices connect and send telemetry.
        </div>
      ) : (
        <div style={{ position: 'relative', paddingLeft: 20 }}>
          <div style={{
            position: 'absolute',
            left: 6,
            top: 0,
            bottom: 0,
            width: 2,
            background: 'var(--border-color)',
          }} />
          {events.map((evt, i) => (
            <div key={i} style={{
              position: 'relative',
              marginBottom: 16,
              paddingLeft: 16,
            }}>
              <div style={{
                position: 'absolute',
                left: -17,
                top: 6,
                width: 10,
                height: 10,
                borderRadius: '50%',
                background: evt.severity === 'Critical' ? '#ef4444' :
                  evt.severity === 'High' ? '#f97316' :
                  evt.severity === 'Medium' ? '#eab308' : '#22c55e',
              }} />
              <div style={{ color: 'var(--text-primary)', fontSize: 13, fontWeight: 600 }}>{evt.eventType}</div>
              <div style={{ color: 'var(--text-secondary)', fontSize: 12 }}>{evt.message}</div>
              <div style={{ color: '#666688', fontSize: 11, marginTop: 2 }}>
                {new Date(evt.timestamp).toLocaleString()}
              </div>
            </div>
          ))}
        </div>
      )}
    </div>
  );
}
