import React, { useState, useEffect } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { useDevice, useCreateDevice, useUpdateDevice, useAssignDevice } from '../hooks/useDevices';
import { useAuth } from '../auth/AuthContext';
import { api } from '../api/client';
import {
  Box,
  Typography,
  Button,
  TextField,
  Paper,
  MenuItem,
  Alert,
} from '@mui/material';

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
    return <Box sx={{ p: 3, color: 'text.secondary' }}>{t("rules.loading")}</Box>;
  }

  return (
    <Box sx={{ maxWidth: 700, mx: 'auto', px: { xs: 0, sm: 0 } }}>
      <Typography variant="h4" sx={{ fontWeight: 700, mb: 3, fontSize: { xs: '1.5rem', sm: '2rem' } }}>
        {isEdit ? 'Edit Device' : 'New Device'}
      </Typography>

      <Paper
        component="form"
        onSubmit={handleSubmit}
        elevation={2}
        sx={{ p: { xs: 2, sm: 3 }, border: '1px solid', borderColor: 'divider' }}
      >
        <TextField
          label="Name *"
          fullWidth
          size="small"
          value={form.deviceName}
          onChange={e => update('deviceName', e.target.value)}
          placeholder="e.g. IsatDock-001"
          error={!!errors.deviceName}
          helperText={errors.deviceName}
          sx={{ mb: 2 }}
        />

        <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', sm: '1fr 1fr' }, gap: 2, mb: 2 }}>
          <TextField
            label="Serial Number *"
            size="small"
            value={form.serialNumber}
            onChange={e => update('serialNumber', e.target.value)}
            placeholder="e.g. ISD-001"
            error={!!errors.serialNumber}
            helperText={errors.serialNumber}
            fullWidth
          />
          <TextField
            label="Device Type *"
            size="small"
            value={form.deviceTypeId}
            onChange={e => update('deviceTypeId', e.target.value)}
            placeholder="e.g. isatdock-100"
            error={!!errors.deviceTypeId}
            helperText={errors.deviceTypeId}
            fullWidth
          />
        </Box>

        <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', sm: '1fr 1fr' }, gap: 2, mb: 2 }}>
          <TextField
            label="Manufacturer *"
            size="small"
            value={form.manufacturer}
            onChange={e => update('manufacturer', e.target.value)}
            placeholder="e.g. Inmarsat"
            error={!!errors.manufacturer}
            helperText={errors.manufacturer}
            fullWidth
          />
          <TextField
            label="Model *"
            size="small"
            value={form.model}
            onChange={e => update('model', e.target.value)}
            placeholder="e.g. IsatDock Pro"
            error={!!errors.model}
            helperText={errors.model}
            fullWidth
          />
        </Box>

        <TextField
          label="Location"
          fullWidth
          size="small"
          value={form.location}
          onChange={e => update('location', e.target.value)}
          placeholder="e.g. Building A, Floor 3"
          sx={{ mb: 2 }}
        />

        <TextField
          label="Description"
          fullWidth
          size="small"
          multiline
          rows={3}
          value={form.description}
          onChange={e => update('description', e.target.value)}
          placeholder="Optional description..."
          sx={{ mb: 2 }}
        />

        <TextField
          select
          label="Assign to User"
          fullWidth
          size="small"
          value={form.tenantId}
          onChange={e => update('tenantId', e.target.value)}
          sx={{ mb: 2 }}
        >
          <MenuItem value="">-- Assign to User (Default: Self) --</MenuItem>
          {users.map(u => (
            <MenuItem key={u.id} value={u.id}>{u.displayName} ({u.email})</MenuItem>
          ))}
        </TextField>
        <Typography variant="caption" color="text.secondary" sx={{ display: 'block', mb: 2 }}>
          Assigning a device to a user places it in their isolated workspace.
        </Typography>

        {errors.submit && (
          <Alert severity="error" sx={{ mb: 2 }}>{errors.submit}</Alert>
        )}

        <Box sx={{ display: 'flex', gap: 2, justifyContent: 'flex-end', mt: 3, flexDirection: { xs: 'column', sm: 'row' } }}>
          <Button
            type="button"
            variant="outlined"
            onClick={() => navigate('/devices')}
            sx={{ width: { xs: '100%', sm: 'auto' } }}
          >
            Cancel
          </Button>
          <Button
            type="submit"
            variant="contained"
            disabled={createDevice.isPending || updateDevice.isPending}
            sx={{ width: { xs: '100%', sm: 'auto' } }}
          >
            {createDevice.isPending || updateDevice.isPending ? 'Saving...' : isEdit ? 'Update Device' : 'Create Device'}
          </Button>
        </Box>
      </Paper>
    </Box>
  );
}
