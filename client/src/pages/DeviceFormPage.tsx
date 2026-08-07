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
  CardContent,
  InputAdornment,
  IconButton,
  Tooltip,
  CircularProgress
} from '@mui/material';
import ArrowBackIcon from '@mui/icons-material/ArrowBack';
import GpsFixedIcon from '@mui/icons-material/GpsFixed';
import GlassCard from '../components/GlassCard';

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
  const [isLocating, setIsLocating] = useState(false);

  const handleGetLocation = () => {
    if (!navigator.geolocation) {
      setErrors(prev => ({ ...prev, location: 'Geolocalización no soportada por su navegador.' }));
      return;
    }
    setIsLocating(true);
    navigator.geolocation.getCurrentPosition(
      (position) => {
        const { latitude, longitude } = position.coords;
        update('location', `${latitude.toFixed(6)}, ${longitude.toFixed(6)}`);
        setIsLocating(false);
      },
      (error) => {
        setIsLocating(false);
        setErrors(prev => ({ ...prev, location: 'No se pudo acceder al GPS. Verifique los permisos del navegador.' }));
      },
      { enableHighAccuracy: true, timeout: 15000, maximumAge: 0 }
    );
  };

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
    return (
      <Box sx={{ display: 'flex', justifyContent: 'center', alignItems: 'center', p: 6, color: 'text.secondary' }}>
        {t("rules.loading")}
      </Box>
    );
  }

  return (
    <Box sx={{ maxWidth: 720, mx: 'auto', px: { xs: 2, sm: 3 }, pb: 6 }}>
      {/* Header */}
      <Box sx={{ mb: { xs: 3, sm: 4 }, display: 'flex', alignItems: 'center', gap: 2 }}>
        <Button
          variant="text"
          color="inherit"
          startIcon={<ArrowBackIcon />}
          onClick={() => navigate('/devices')}
          sx={{ minWidth: 0, px: 1, opacity: 0.6, '&:hover': { opacity: 1 } }}
        />
        <Box>
          <Typography variant="h4" sx={{ fontWeight: 800, fontSize: { xs: '1.5rem', sm: '2rem' } }}>
            {isEdit ? 'Editar Dispositivo' : 'Nuevo Dispositivo'}
          </Typography>
          <Typography variant="body2" color="text.secondary" sx={{ mt: 0.5, fontWeight: 500 }}>
            {isEdit ? 'Actualiza los datos del dispositivo' : 'Registra un nuevo dispositivo en la plataforma'}
          </Typography>
        </Box>
      </Box>

      <GlassCard>
        <CardContent sx={{ p: { xs: 2, sm: 3 } }}>
          <Box component="form" onSubmit={handleSubmit}>
            <TextField
              label="Nombre *"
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
                label="Número de Serie *"
                size="small"
                value={form.serialNumber}
                onChange={e => update('serialNumber', e.target.value)}
                placeholder="e.g. ISD-001"
                error={!!errors.serialNumber}
                helperText={errors.serialNumber}
                fullWidth
              />
              <TextField
                label="Tipo de Dispositivo *"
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
                label="Fabricante *"
                size="small"
                value={form.manufacturer}
                onChange={e => update('manufacturer', e.target.value)}
                placeholder="e.g. Inmarsat"
                error={!!errors.manufacturer}
                helperText={errors.manufacturer}
                fullWidth
              />
              <TextField
                label="Modelo *"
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
              label="Coordenadas GPS (Latitud, Longitud)"
              fullWidth
              size="small"
              value={form.location}
              onChange={e => update('location', e.target.value)}
              placeholder="e.g. -12.043123, -77.028212"
              error={!!errors.location}
              helperText={errors.location}
              sx={{ mb: 2 }}
              // @ts-ignore
              InputProps={{
                endAdornment: (
                  <InputAdornment position="end">
                    <Tooltip title="Obtener mi ubicación actual">
                      <IconButton onClick={handleGetLocation} edge="end" disabled={isLocating} color="primary">
                        {isLocating ? <CircularProgress size={20} /> : <GpsFixedIcon />}
                      </IconButton>
                    </Tooltip>
                  </InputAdornment>
                )
              } as any}
            />

            <TextField
              label="Descripción"
              fullWidth
              size="small"
              multiline
              rows={3}
              value={form.description}
              onChange={e => update('description', e.target.value)}
              placeholder="Descripción opcional..."
              sx={{ mb: 2 }}
            />

            <TextField
              select
              label="Asignar a Usuario"
              fullWidth
              size="small"
              value={form.tenantId}
              onChange={e => update('tenantId', e.target.value)}
              sx={{ mb: 1 }}
            >
              <MenuItem value="">-- Asignar a Usuario (Por defecto: propio) --</MenuItem>
              {users.map(u => (
                <MenuItem key={u.id} value={u.id}>{u.displayName} ({u.email})</MenuItem>
              ))}
            </TextField>
            <Typography variant="caption" color="text.secondary" sx={{ display: 'block', mb: 3 }}>
              Asignar un dispositivo a un usuario lo coloca en su espacio de trabajo aislado.
            </Typography>

            {errors.submit && (
              <Alert severity="error" sx={{ mb: 2 }}>{errors.submit}</Alert>
            )}

            <Box sx={{ display: 'flex', gap: 2, justifyContent: 'flex-end', mt: 1, flexDirection: { xs: 'column-reverse', sm: 'row' } }}>
              <Button
                type="button"
                variant="outlined"
                onClick={() => navigate('/devices')}
                sx={{ width: { xs: '100%', sm: 'auto' }, borderRadius: 2 }}
              >
                Cancelar
              </Button>
              <Button
                type="submit"
                variant="contained"
                disabled={createDevice.isPending || updateDevice.isPending}
                sx={{ width: { xs: '100%', sm: 'auto' }, borderRadius: 2, fontWeight: 700, px: 4 }}
              >
                {createDevice.isPending || updateDevice.isPending ? 'Guardando...' : isEdit ? 'Actualizar Dispositivo' : 'Crear Dispositivo'}
              </Button>
            </Box>
          </Box>
        </CardContent>
      </GlassCard>
    </Box>
  );
}
