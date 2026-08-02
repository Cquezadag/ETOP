import React, { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useDevices, useDeleteDevice } from '../hooks/useDevices';
import { useAuth } from '../auth/AuthContext';

const statusColors: Record<string, string> = {
  Online: '#22c55e',
  Offline: '#8888aa',
  Degraded: '#eab308',
  Maintenance: '#f97316',
  Decommissioned: '#ef4444',
};

export default function DevicesPage() {
  const navigate = useNavigate();
  const { hasPermission } = useAuth();
  const [search, setSearch] = useState('');
  const [statusFilter, setStatusFilter] = useState('');
  const { data: devices, isLoading, error } = useDevices(search || undefined, statusFilter || undefined);
  const deleteDevice = useDeleteDevice();
  const canCreate = hasPermission('device:create');
  const canUpdate = hasPermission('device:update');
  const canDelete = hasPermission('device:delete');

  const handleDelete = async (id: string, name: string) => {
    if (!confirm(`Delete device "${name}"? This will mark it as decommissioned.`)) return;
    deleteDevice.mutate(id);
  };

  return (
    <div style={{ padding: 24, maxWidth: 1400 }}>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 24 }}>
        <h1 style={{ fontSize: 22, fontWeight: 700, color: '#e0e0ff', margin: 0 }}>Devices</h1>
        {canCreate && (
          <button
            onClick={() => navigate('/devices/new')}
            style={{
              padding: '10px 20px',
              borderRadius: 8,
              background: 'linear-gradient(135deg, #60a5fa, #a78bfa)',
              border: 'none',
              color: '#fff',
              fontSize: 14,
              fontWeight: 600,
              cursor: 'pointer',
            }}
          >
            + New Device
          </button>
        )}
      </div>

      {/* Filters */}
      <div style={{ display: 'flex', gap: 12, marginBottom: 20 }}>
        <input
          type="text"
          placeholder="Search devices..."
          value={search}
          onChange={e => setSearch(e.target.value)}
          style={{
            flex: 1,
            padding: '10px 14px',
            borderRadius: 8,
            background: '#1a1a2e',
            border: '1px solid #2a2a4a',
            color: '#e0e0ff',
            fontSize: 14,
            outline: 'none',
          }}
        />
        <select
          value={statusFilter}
          onChange={e => setStatusFilter(e.target.value)}
          style={{
            padding: '10px 14px',
            borderRadius: 8,
            background: '#1a1a2e',
            border: '1px solid #2a2a4a',
            color: '#e0e0ff',
            fontSize: 14,
            outline: 'none',
            minWidth: 150,
          }}
        >
          <option value="">All Status</option>
          <option value="Online">Online</option>
          <option value="Offline">Offline</option>
          <option value="Degraded">Degraded</option>
          <option value="Maintenance">Maintenance</option>
          <option value="Decommissioned">Decommissioned</option>
        </select>
      </div>

      {isLoading && <div style={{ color: '#8888aa', padding: 24 }}>Loading devices...</div>}
      {error && <div style={{ color: '#ef4444', padding: 24 }}>Error loading devices</div>}

      {devices && (
        <div style={{
          background: '#1a1a2e',
          borderRadius: 12,
          border: '1px solid #2a2a4a',
          overflow: 'hidden',
        }}>
          <table style={{ width: '100%', borderCollapse: 'collapse' }}>
            <thead>
              <tr style={{ borderBottom: '1px solid #2a2a4a' }}>
                {['Name', 'Type', 'Manufacturer', 'Model', 'Status', 'Location', 'Actions'].map(h => (
                  <th key={h} style={{
                    padding: '12px 16px',
                    textAlign: 'left',
                    fontSize: 12,
                    fontWeight: 600,
                    color: '#8888aa',
                    textTransform: 'uppercase',
                    letterSpacing: '0.05em',
                  }}>{h}</th>
                ))}
              </tr>
            </thead>
            <tbody>
              {devices.length === 0 ? (
                <tr>
                  <td colSpan={7} style={{ padding: 40, textAlign: 'center', color: '#8888aa' }}>
                    No devices found. Create your first device to get started.
                  </td>
                </tr>
              ) : (
                devices.map(device => (
                  <tr key={device.id} style={{ borderBottom: '1px solid #2a2a4a' }}>
                    <td style={{ padding: '12px 16px', fontSize: 14, fontWeight: 500, color: '#e0e0ff' }}>
                      {device.deviceName}
                    </td>
                    <td style={{ padding: '12px 16px', fontSize: 13, color: '#8888aa' }}>
                      {device.deviceTypeId}
                    </td>
                    <td style={{ padding: '12px 16px', fontSize: 13, color: '#8888aa' }}>
                      {device.manufacturer}
                    </td>
                    <td style={{ padding: '12px 16px', fontSize: 13, color: '#8888aa' }}>
                      {device.model}
                    </td>
                    <td style={{ padding: '12px 16px' }}>
                      <span style={{
                        display: 'inline-block',
                        padding: '3px 10px',
                        borderRadius: 12,
                        fontSize: 12,
                        fontWeight: 500,
                        background: `${statusColors[device.status] || '#8888aa'}22`,
                        color: statusColors[device.status] || '#8888aa',
                      }}>
                        {device.status}
                      </span>
                    </td>
                    <td style={{ padding: '12px 16px', fontSize: 13, color: '#8888aa' }}>
                      {device.deviceLocation || '-'}
                    </td>
                    <td style={{ padding: '12px 16px' }}>
                      <div style={{ display: 'flex', gap: 8 }}>
                        <button
                          onClick={() => navigate(`/devices/${device.id}`)}
                          style={{
                            padding: '6px 12px', borderRadius: 6,
                            background: '#1a1a3a', border: '1px solid #2a2a4a',
                            color: '#22c55e', fontSize: 12, cursor: 'pointer',
                          }}
                        >View</button>
                        {canUpdate && (
                          <button
                            onClick={() => navigate(`/devices/${device.id}/edit`)}
                            style={{
                              padding: '6px 12px', borderRadius: 6,
                              background: '#1a1a3a', border: '1px solid #2a2a4a',
                              color: '#60a5fa', fontSize: 12, cursor: 'pointer',
                            }}
                          >Edit</button>
                        )}
                        {canDelete && (
                          <button
                            onClick={() => handleDelete(device.id, device.deviceName)}
                            style={{
                              padding: '6px 12px', borderRadius: 6,
                              background: '#1a1a3a', border: '1px solid #2a2a4a',
                              color: '#ef4444', fontSize: 12, cursor: 'pointer',
                            }}
                          >Delete</button>
                        )}
                      </div>
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}
