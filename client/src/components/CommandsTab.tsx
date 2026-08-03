import React, { useState } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { api } from '../api/client';
import { CommandHistory } from '../api/types';

const statusColors: Record<string, string> = {
  Pending: 'var(--text-secondary)',
  Queued: '#a78bfa',
  Dispatched: '#60a5fa',
  InProgress: '#60a5fa',
  Completed: '#22c55e',
  Failed: '#ef4444',
  TimedOut: '#f97316',
  Cancelled: 'var(--text-secondary)',
};

const PRESET_COMMANDS = [
  { type: 'GET_STATUS', label: 'Get Status', description: 'Get device status (RSSI, battery, GPS, alarms)' },
  { type: 'GET_TELEMETRY', label: 'Get Telemetry', description: 'Get latest telemetry data' },
  { type: 'GET_RSSI', label: 'Get RSSI', description: 'Get signal strength' },
  { type: 'GET_BATTERY', label: 'Get Battery', description: 'Get battery level' },
  { type: 'GET_GPS', label: 'Get GPS', description: 'Get GPS coordinates' },
  { type: 'GET_ALARMS', label: 'Get Alarms', description: 'Get active alarms' },
  { type: 'RESTART', label: 'Restart', description: 'Restart the device' },
];

export default function CommandsTab({ deviceId, canExecute = true }: { deviceId: string; canExecute?: boolean }) {
  const queryClient = useQueryClient();
  const [selectedCommand, setSelectedCommand] = useState('');
  const [customParams, setCustomParams] = useState('');
  const [resultMessage, setResultMessage] = useState<{ type: 'success' | 'error'; text: string } | null>(null);

  const { data: commands, isLoading } = useQuery({
    queryKey: ['commands', deviceId],
    queryFn: () => api.getDeviceCommands(deviceId, 50),
    refetchInterval: 5000,
  });

  const sendCommandMutation = useMutation({
    mutationFn: ({ commandType, parameters }: { commandType: string; parameters?: Record<string, any> }) =>
      api.sendCommand(deviceId, commandType, parameters),
    onSuccess: (result) => {
      queryClient.invalidateQueries({ queryKey: ['commands', deviceId] });
      if (result.success) {
        setResultMessage({ type: 'success', text: result.output || 'Command executed successfully' });
      } else {
        setResultMessage({ type: 'error', text: result.error || 'Command failed' });
      }
      setTimeout(() => setResultMessage(null), 5000);
    },
    onError: (error: any) => {
      setResultMessage({ type: 'error', text: error.message || 'Failed to send command' });
      setTimeout(() => setResultMessage(null), 5000);
    },
  });

  const handleSendCommand = () => {
    if (!selectedCommand) return;
    let params: Record<string, any> | undefined;
    if (customParams.trim()) {
      try {
        params = JSON.parse(customParams);
      } catch {
        setResultMessage({ type: 'error', text: 'Invalid JSON parameters' });
        setTimeout(() => setResultMessage(null), 3000);
        return;
      }
    }
    sendCommandMutation.mutate({ commandType: selectedCommand, parameters: params });
  };

  return (
    <div>
      {/* Execute Command */}
      {canExecute && (
      <div style={{
        background: 'var(--bg-paper)',
        borderRadius: 12,
        padding: 20,
        border: '1px solid var(--border-color)',
        marginBottom: 24,
      }}>
        <h3 style={{ color: 'var(--text-primary)', fontSize: 16, marginBottom: 16 }}>Execute Command</h3>

        <div style={{ display: 'grid', gridTemplateColumns: 'repeat(4, 1fr)', gap: 8, marginBottom: 16 }}>
          {PRESET_COMMANDS.map(cmd => (
            <button
              key={cmd.type}
              onClick={() => { setSelectedCommand(cmd.type); setCustomParams(''); }}
              style={{
                padding: '10px 12px',
                borderRadius: 8,
                background: selectedCommand === cmd.type ? '#2a2a5a' : '#12122a',
                border: `1px solid ${selectedCommand === cmd.type ? '#60a5fa' : 'var(--border-color)'}`,
                color: selectedCommand === cmd.type ? '#60a5fa' : 'var(--text-primary)',
                fontSize: 12,
                fontWeight: 500,
                cursor: 'pointer',
                textAlign: 'left',
              }}
            >
              <div style={{ fontWeight: 600 }}>{cmd.label}</div>
              <div style={{ fontSize: 10, color: 'var(--text-secondary)', marginTop: 2 }}>{cmd.description}</div>
            </button>
          ))}
        </div>

        <div style={{ display: 'flex', gap: 12, alignItems: 'flex-end' }}>
          <div style={{ flex: 1 }}>
            <label style={{ display: 'block', color: 'var(--text-secondary)', fontSize: 12, marginBottom: 4 }}>Command Type</label>
            <input
              type="text"
              value={selectedCommand}
              onChange={e => setSelectedCommand(e.target.value)}
              placeholder="e.g. GET_STATUS, ECHO, SET_RSSI"
              style={{
                width: '100%',
                padding: '10px 12px',
                borderRadius: 8,
                background: '#12122a',
                border: '1px solid var(--border-color)',
                color: 'var(--text-primary)',
                fontSize: 13,
                outline: 'none',
              }}
            />
          </div>
          <div style={{ flex: 1 }}>
            <label style={{ display: 'block', color: 'var(--text-secondary)', fontSize: 12, marginBottom: 4 }}>Parameters (JSON, optional)</label>
            <input
              type="text"
              value={customParams}
              onChange={e => setCustomParams(e.target.value)}
              placeholder='{"Message": "hello"} or "hello world"'
              style={{
                width: '100%',
                padding: '10px 12px',
                borderRadius: 8,
                background: '#12122a',
                border: '1px solid var(--border-color)',
                color: 'var(--text-primary)',
                fontSize: 13,
                outline: 'none',
              }}
            />
          </div>
          <button
            onClick={handleSendCommand}
            disabled={!selectedCommand || sendCommandMutation.isPending}
            style={{
              padding: '10px 24px',
              borderRadius: 8,
              background: selectedCommand && !sendCommandMutation.isPending
                ? 'linear-gradient(135deg, #60a5fa, #a78bfa)'
                : 'var(--border-color)',
              border: 'none',
              color: '#fff',
              fontSize: 13,
              fontWeight: 600,
              cursor: selectedCommand && !sendCommandMutation.isPending ? 'pointer' : 'not-allowed',
              opacity: sendCommandMutation.isPending ? 0.7 : 1,
            }}
          >
            {sendCommandMutation.isPending ? 'Sending...' : 'Send'}
          </button>
        </div>

        {resultMessage && (
          <div style={{
            marginTop: 12,
            padding: '10px 14px',
            borderRadius: 8,
            background: resultMessage.type === 'success' ? '#0a2a0a' : '#2a0a0a',
            border: `1px solid ${resultMessage.type === 'success' ? '#22c55e' : '#ef4444'}`,
            color: resultMessage.type === 'success' ? '#22c55e' : '#ef4444',
            fontSize: 13,
          }}>
            {resultMessage.text}
          </div>
        )}
      </div>
      )}

      {/* Command History */}
      <div style={{
        background: 'var(--bg-paper)',
        borderRadius: 12,
        padding: 20,
        border: '1px solid var(--border-color)',
      }}>
        <h3 style={{ color: 'var(--text-primary)', fontSize: 16, marginBottom: 16 }}>Command History</h3>

        {isLoading ? (
          <div style={{ color: 'var(--text-secondary)', fontSize: 13, textAlign: 'center', padding: 20 }}>Loading...</div>
        ) : !commands || commands.length === 0 ? (
          <div style={{ color: 'var(--text-secondary)', fontSize: 13, textAlign: 'center', padding: 20 }}>
            No commands sent yet. Use the form above to send your first command.
          </div>
        ) : (
          <div style={{ maxHeight: 500, overflowY: 'auto' }}>
            <table style={{ width: '100%', borderCollapse: 'collapse' }}>
              <thead>
                <tr>
                  {['Command', 'Status', 'Sent', 'Duration', 'Result'].map(h => (
                    <th key={h} style={{
                      textAlign: 'left',
                      padding: '8px 12px',
                      fontSize: 11,
                      fontWeight: 600,
                      color: 'var(--text-secondary)',
                      borderBottom: '1px solid var(--border-color)',
                      textTransform: 'uppercase',
                    }}>{h}</th>
                  ))}
                </tr>
              </thead>
              <tbody>
                {commands.map((cmd: CommandHistory) => (
                  <tr key={cmd.id} style={{ borderBottom: '1px solid #1e1e3a' }}>
                    <td style={{ padding: '10px 12px' }}>
                      <div style={{ color: 'var(--text-primary)', fontSize: 13, fontWeight: 500 }}>{cmd.commandType}</div>
                    </td>
                    <td style={{ padding: '10px 12px' }}>
                      <span style={{
                        display: 'inline-block',
                        padding: '3px 10px',
                        borderRadius: 12,
                        fontSize: 11,
                        fontWeight: 500,
                        background: `${statusColors[cmd.status] || 'var(--text-secondary)'}22`,
                        color: statusColors[cmd.status] || 'var(--text-secondary)',
                      }}>
                        {cmd.status}
                      </span>
                    </td>
                    <td style={{ padding: '10px 12px', color: 'var(--text-secondary)', fontSize: 12 }}>
                      {new Date(cmd.sentAt).toLocaleString()}
                    </td>
                    <td style={{ padding: '10px 12px', color: 'var(--text-secondary)', fontSize: 12 }}>
                      {cmd.executionTime?.totalSeconds != null ? `${cmd.executionTime.totalSeconds.toFixed(1)}s` : '-'}
                    </td>
                    <td style={{ padding: '10px 12px', maxWidth: 300 }}>
                      {cmd.resultOutput && (
                        <div style={{
                          color: '#22c55e',
                          fontSize: 12,
                          fontFamily: 'monospace',
                          overflow: 'hidden',
                          textOverflow: 'ellipsis',
                          whiteSpace: 'nowrap',
                        }}>
                          {cmd.resultOutput}
                        </div>
                      )}
                      {cmd.errorMessage && (
                        <div style={{
                          color: '#ef4444',
                          fontSize: 12,
                          fontFamily: 'monospace',
                        }}>
                          {cmd.errorMessage}
                        </div>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>
    </div>
  );
}
