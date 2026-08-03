import React, { useState, useEffect } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { useDevice, useCreateDevice, useUpdateDevice, useAssignDevice } from '../hooks/useDevices';
import { useAuth } from '../auth/AuthContext';
import { api } from '../api/client';

const inputStyle: React.CSSProperties = {
  width: '100%',
  padding: '10px 14px',
  borderRadius: 8,
  background: 'var(--bg-paper)',
  border: '1px solid var(--border-color)',
  color: 'var(--text-primary)',
  fontSize: 14,
  outline: 'none',
  boxSizing: 'border-box',
};

const labelStyle: React.CSSProperties = {
  display: 'block',
  fontSize: 13,
  color: 'var(--text-secondary)',
  marginBottom: 6,
};

const fieldStyle: React.CSSProperties = {
  marginBottom: 16,
};

export default function DeviceFormPage() {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const { id } = useParams<{ id: string }>();
  const isEdit = !!id;

  const { data: existingDevice, isLoading: loadingDevice } = useDevice(id || '');
  const createDevice = useCreateDevice();
  const updateDevice = useUpdateDevice();
  const assignDevice = useAssignDevice();
  const { hasRole, user } = useAuth();
  const isAdmin = hasRole('Admin');
  const [users, setUsers] = useState<any[]>([]);

  useEffect(() => {
    api.getUsers().then(res => setUsers(res.users || [])).catch(console.error);
  }, []);

  const [form, setForm] = useState({
    deviceName: '',
    serialNumber: '',
    model: '',
    manufacturer: '',
    deviceTypeId: '',
    description: '',
    location: '',
    status: 'Offline',
    tenantId: '',
  });
  const [errors, setErrors] = useState<Record<string, string>>({});

  useEffect(() => {
    if (isEdit && existingDevice && existingDevice.device) {
      setForm({
        deviceName: existingDevice.device.deviceName || '',
        serialNumber: existingDevice.device.serialNumber || '',
        model: existingDevice.device.model || '',
        manufacturer: existingDevice.device.manufacturer || '',
        deviceTypeId: existingDevice.device.deviceTypeId || '',
        description: existingDevice.device.description || '',
        location: existingDevice.device.deviceLocation || '',
        status: existingDevice.device.status || 'Offline',
        tenantId: existingDevice.device.tenantId || '',
      });
    }
  }, [isEdit, existingDevice]);

  const validate = (): boolean => {
    const errs: Record<string, string> = {};
    if (!form.deviceName.trim()) errs.deviceName = 'Name is required';
    if (form.deviceName.length < 2) errs.deviceName = 'Name must be at least 2 characters';
    if (!form.serialNumber.trim()) errs.serialNumber = 'Serial number is required';
    if (!form.model.trim()) errs.model = 'Model is required';
    if (!form.manufacturer.trim()) errs.manufacturer = 'Manufacturer is required';
    if (!form.deviceTypeId.trim()) errs.deviceTypeId = 'Device type is required';
    setErrors(errs);
    return Object.keys(errs).length === 0;
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!validate()) return;

    try {
      if (isEdit && id) {
        await updateDevice.mutateAsync({ id, ...form });
        if (form.tenantId && existingDevice?.device?.tenantId !== form.tenantId) {
          await assignDevice.mutateAsync({ id, tenantId: form.tenantId });
        }
      } else {
        const res = await createDevice.mutateAsync(form);
        if (form.tenantId && form.tenantId !== user?.tenantId) {
          await assignDevice.mutateAsync({ id: res.id, tenantId: form.tenantId });
        }
      }
      navigate('/devices');
    } catch (err: any) {
      setErrors({ submit: err.message || 'Failed to save device' });
    }
  };

  const update = (field: string, value: string) => {
    setForm(prev => ({ ...prev, [field]: value }));
    if (errors[field]) setErrors(prev => ({ ...prev, [field]: '' }));
  };

  if (isEdit && loadingDevice) {
    return <div style={{ padding: 24, color: 'var(--text-secondary)' }}>{t("rules.loading")}</div>;
  }

  return (
    <div style={{ padding: 24, maxWidth: 700 }}>
      <h1 style={{ fontSize: 22, fontWeight: 700, color: 'var(--text-primary)', margin: '0 0 24px' }}>
        {isEdit ? 'Edit Device' : 'New Device'}
      </h1>

      <form onSubmit={handleSubmit} style={{
        background: 'var(--bg-paper)',
        borderRadius: 12,
        border: '1px solid var(--border-color)',
        padding: 24,
      }}>
        <div style={fieldStyle}>
          <label style={labelStyle}>Name *</label>
          <input
            style={{ ...inputStyle, borderColor: errors.deviceName ? '#ef4444' : 'var(--border-color)' }}
            value={form.deviceName}
            onChange={e => update('deviceName', e.target.value)}
            placeholder="e.g. IsatDock-001"
          />
          {errors.deviceName && <div style={{ color: '#ef4444', fontSize: 12, marginTop: 4 }}>{errors.deviceName}</div>}
        </div>

        <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 16 }}>
          <div style={fieldStyle}>
            <label style={labelStyle}>Serial Number *</label>
            <input
              style={{ ...inputStyle, borderColor: errors.serialNumber ? '#ef4444' : 'var(--border-color)' }}
              value={form.serialNumber}
              onChange={e => update('serialNumber', e.target.value)}
              placeholder="e.g. ISD-001"
            />
            {errors.serialNumber && <div style={{ color: '#ef4444', fontSize: 12, marginTop: 4 }}>{errors.serialNumber}</div>}
          </div>
          <div style={fieldStyle}>
            <label style={labelStyle}>Device Type *</label>
            <input
              style={{ ...inputStyle, borderColor: errors.deviceTypeId ? '#ef4444' : 'var(--border-color)' }}
              value={form.deviceTypeId}
              onChange={e => update('deviceTypeId', e.target.value)}
              placeholder="e.g. isatdock-100"
            />
            {errors.deviceTypeId && <div style={{ color: '#ef4444', fontSize: 12, marginTop: 4 }}>{errors.deviceTypeId}</div>}
          </div>
        </div>

        <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 16 }}>
          <div style={fieldStyle}>
            <label style={labelStyle}>Manufacturer *</label>
            <input
              style={{ ...inputStyle, borderColor: errors.manufacturer ? '#ef4444' : 'var(--border-color)' }}
              value={form.manufacturer}
              onChange={e => update('manufacturer', e.target.value)}
              placeholder="e.g. Inmarsat"
            />
            {errors.manufacturer && <div style={{ color: '#ef4444', fontSize: 12, marginTop: 4 }}>{errors.manufacturer}</div>}
          </div>
          <div style={fieldStyle}>
            <label style={labelStyle}>Model *</label>
            <input
              style={{ ...inputStyle, borderColor: errors.model ? '#ef4444' : 'var(--border-color)' }}
              value={form.model}
              onChange={e => update('model', e.target.value)}
              placeholder="e.g. IsatDock Pro"
            />
            {errors.model && <div style={{ color: '#ef4444', fontSize: 12, marginTop: 4 }}>{errors.model}</div>}
          </div>
        </div>

        <div style={fieldStyle}>
          <label style={labelStyle}>Location</label>
          <input
            style={inputStyle}
            value={form.location}
            onChange={e => update('location', e.target.value)}
            placeholder="e.g. Building A, Floor 3"
          />
        </div>

        <div style={fieldStyle}>
          <label style={labelStyle}>Description</label>
          <textarea
            style={{ ...inputStyle, minHeight: 80, resize: 'vertical' }}
            value={form.description}
            onChange={e => update('description', e.target.value)}
            placeholder="Optional description..."
          />
        </div>

          <div style={fieldStyle}>
            <label style={labelStyle}>Asignar a Usuario</label>
            <select
              style={{ ...inputStyle, appearance: 'auto' }}
              value={form.tenantId}
              onChange={e => update('tenantId', e.target.value)}
            >
              <option value="">-- Assign to User (Default: Self) --</option>
              {users.map(u => (
                <option key={u.id} value={u.id}>{u.displayName} ({u.email})</option>
              ))}
            </select>
            <div style={{ color: 'var(--text-secondary)', fontSize: 12, marginTop: 4 }}>
              Assigning a device to a user places it in their isolated workspace.
            </div>
            {/* DEBUG INFO */}
            <div style={{ fontSize: 10, color: 'gray' }}>
              DEBUG: roles={JSON.stringify(user?.roles)}
            </div>
          </div>

        {errors.submit && (
          <div style={{ color: '#ef4444', fontSize: 13, marginBottom: 16, padding: 10, background: 'var(--error-bg)', borderRadius: 6 }}>
            {errors.submit}
          </div>
        )}

        <div style={{ display: 'flex', gap: 12, justifyContent: 'flex-end', marginTop: 8 }}>
          <button
            type="button"
            onClick={() => navigate('/devices')}
            style={{
              padding: '10px 20px', borderRadius: 8,
              background: 'var(--bg-surface)', border: '1px solid var(--border-color)',
              color: 'var(--text-secondary)', fontSize: 14, cursor: 'pointer',
            }}
          >
            Cancel
          </button>
          <button
            type="submit"
            disabled={createDevice.isPending || updateDevice.isPending}
            style={{
              padding: '10px 24px', borderRadius: 8,
              background: 'linear-gradient(135deg, #60a5fa, #a78bfa)',
              border: 'none', color: '#fff', fontSize: 14, fontWeight: 600,
              cursor: 'pointer', opacity: (createDevice.isPending || updateDevice.isPending) ? 0.6 : 1,
            }}
          >
            {createDevice.isPending || updateDevice.isPending ? 'Saving...' : isEdit ? 'Update Device' : 'Create Device'}
          </button>
        </div>
      </form>
    </div>
  );
}
