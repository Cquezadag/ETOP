import React, { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { useDevices, useDeleteDevice } from '../hooks/useDevices';
import { useAuth } from '../auth/AuthContext';
import { ConfirmModal } from '../components/ConfirmModal';
import GlassCard from '../components/GlassCard';
import {
  Box,
  Typography,
  Button,
  TextField,
  MenuItem,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Chip,
  CircularProgress,
  Alert,
  Card,
  CardContent,
  CardActions,
} from '@mui/material';
import AddIcon from '@mui/icons-material/Add';

function getStatusColor(status: string): "default" | "primary" | "secondary" | "error" | "info" | "success" | "warning" {
  switch (status) {
    case 'Online': return 'success';
    case 'Offline': return 'default';
    case 'Degraded': return 'warning';
    case 'Maintenance': return 'warning';
    case 'Decommissioned': return 'error';
    default: return 'default';
  }
}

export default function DevicesPage() {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const { hasPermission } = useAuth();
  const [search, setSearch] = useState('');
  const [statusFilter, setStatusFilter] = useState('');
  const { data: devices, isLoading, error } = useDevices(search || undefined, statusFilter || undefined);
  const deleteDevice = useDeleteDevice();
  const [confirmState, setConfirmState] = useState({ open: false, id: '', name: '' });
  const canCreate = hasPermission('device:create');
  const canUpdate = hasPermission('device:update');
  const canDelete = hasPermission('device:delete');

  const handleDelete = (id: string, name: string) => {
    setConfirmState({ open: true, id, name });
  };

  const confirmDelete = () => {
    if (confirmState.id) deleteDevice.mutate(confirmState.id);
    setConfirmState({ open: false, id: '', name: '' });
  };

  return (
    <Box sx={{ px: { xs: 2, sm: 3 }, pb: 6 }}>
      {/* Page Header */}
      <Box sx={{ mb: { xs: 3, sm: 4 }, display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexDirection: { xs: 'column', sm: 'row' }, gap: 2 }}>
        <Box>
          <Typography variant="h4" sx={{ fontWeight: 800, fontSize: { xs: '1.5rem', sm: '2rem' } }}>{t('devices.title')}</Typography>
          <Typography variant="body2" color="text.secondary" sx={{ mt: 0.5, fontWeight: 500 }}>{t('devices.subtitle')}</Typography>
        </Box>
        {canCreate && (
          <Button
            variant="contained"
            startIcon={<AddIcon />}
            onClick={() => navigate('/devices/new')}
            sx={{ borderRadius: 2, fontWeight: 700, px: 3, width: { xs: '100%', sm: 'auto' } }}
          >
            New Device
          </Button>
        )}
      </Box>

      {/* Filters */}
      <GlassCard sx={{ mb: 3, p: 2 }}>
        <Box sx={{ display: 'flex', gap: 2, flexDirection: { xs: 'column', sm: 'row' } }}>
          <TextField
            label={t("devices.search")}
            variant="outlined"
            size="small"
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            sx={{ flex: 1 }}
          />
          <TextField
            select
            label={t("devices.status")}
            variant="outlined"
            size="small"
            value={statusFilter}
            onChange={(e) => setStatusFilter(e.target.value)}
            sx={{ minWidth: { xs: '100%', sm: 150 } }}
          >
            <MenuItem value="">{t("devices.allStatus")}</MenuItem>
            <MenuItem value="Online">{t("dashboard.online")}</MenuItem>
            <MenuItem value="Offline">{t("dashboard.offline")}</MenuItem>
            <MenuItem value="Degraded">{t("dashboard.warning")}</MenuItem>
            <MenuItem value="Maintenance">{t("dashboard.maintenance")}</MenuItem>
            <MenuItem value="Decommissioned">{t("dashboard.levels.critical")}</MenuItem>
          </TextField>
        </Box>
      </GlassCard>

      {isLoading && (
        <Box sx={{ display: 'flex', justifyContent: 'center', p: 4 }}>
          <CircularProgress />
        </Box>
      )}

      {error && (
        <Alert severity="error" sx={{ mb: 3 }}>{t("devices.loadingError")}</Alert>
      )}

      {devices && (
        <>
          {/* Card layout for mobile */}
          <Box sx={{ display: { xs: 'flex', md: 'none' }, flexDirection: 'column' }}>
            {devices.length === 0 ? (
              <GlassCard sx={{ p: 4, textAlign: 'center' }}>
                <Typography variant="h2" sx={{ mb: 2 }}>🛰️</Typography>
                <Typography variant="h6" color="text.secondary">{t("devices.noDevices")}</Typography>
              </GlassCard>
            ) : devices.map((device) => (
              <GlassCard key={device.id} sx={{ mb: 2 }}>
                <CardContent sx={{ pb: 1 }}>
                  <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', mb: 1 }}>
                    <Box>
                      <Typography variant="body1" sx={{ fontWeight: 700 }}>{device.deviceName}</Typography>
                      {device.deviceLocation && (
                        <Typography variant="caption" color="text.secondary">{device.deviceLocation}</Typography>
                      )}
                    </Box>
                    <Chip label={t(`dashboard.${device.status.toLowerCase()}`, device.status)} size="small" color={getStatusColor(device.status)} sx={{ fontWeight: 700 }} />
                  </Box>
                  <Typography variant="caption" color="text.secondary">{device.deviceTypeId} • {device.manufacturer}</Typography>
                </CardContent>
                <CardActions sx={{ px: 2, pb: 2, pt: 0, gap: 1 }}>
                  <Button size="small" variant="contained" onClick={() => navigate(`/devices/${device.id}`)} sx={{ flex: 1, borderRadius: 2, fontWeight: 600 }}>{t('devices.view')}</Button>
                  {canUpdate && <Button size="small" variant="outlined" onClick={() => navigate(`/devices/${device.id}/edit`)} sx={{ flex: 1, borderRadius: 2 }}>{t('devices.edit')}</Button>}
                  {canDelete && <Button size="small" variant="outlined" color="error" onClick={() => handleDelete(device.id, device.deviceName)} sx={{ flex: 1, borderRadius: 2 }}>{t('devices.delete')}</Button>}
                </CardActions>
              </GlassCard>
            ))}
          </Box>

          {/* Table layout for desktop */}
          <GlassCard sx={{ overflow: 'hidden', display: { xs: 'none', md: 'block' } }}>
            <TableContainer>
              <Table sx={{ minWidth: 600 }} aria-label="devices table">
                <TableHead>
                  <TableRow sx={{ '& th': { fontWeight: 700, borderBottom: '2px solid', borderColor: 'divider', bgcolor: 'transparent' } }}>
                    <TableCell>{t("devices.table.name")}</TableCell>
                    <TableCell>{t("devices.table.type")}</TableCell>
                    <TableCell sx={{ display: { lg: 'table-cell' } }}>{t("devices.table.manufacturer")}</TableCell>
                    <TableCell sx={{ display: { lg: 'table-cell' } }}>{t("devices.table.model")}</TableCell>
                    <TableCell>{t("devices.status")}</TableCell>
                    <TableCell>{t("devices.table.location")}</TableCell>
                    <TableCell align="right">{t("devices.table.actions")}</TableCell>
                  </TableRow>
                </TableHead>
                <TableBody>
                  {devices.length === 0 ? (
                    <TableRow>
                      <TableCell colSpan={7}>
                        <Box sx={{ textAlign: 'center', py: 8, opacity: 0.6 }}>
                          <Typography variant="h2" sx={{ mb: 2 }}>🛰️</Typography>
                          <Typography variant="h6" color="text.secondary">{t('devices.noDevices')}</Typography>
                        </Box>
                      </TableCell>
                    </TableRow>
                  ) : devices.map((device) => (
                    <TableRow key={device.id} sx={{ '&:last-child td': { border: 0 }, '&:hover': { bgcolor: 'action.hover' }, transition: 'background 0.15s' }}>
                      <TableCell component="th" scope="row" sx={{ fontWeight: 600 }}>{device.deviceName}</TableCell>
                      <TableCell color="text.secondary">{device.deviceTypeId}</TableCell>
                      <TableCell sx={{ display: { lg: 'table-cell' } }} color="text.secondary">{device.manufacturer}</TableCell>
                      <TableCell sx={{ display: { lg: 'table-cell' } }} color="text.secondary">{device.model}</TableCell>
                      <TableCell><Chip label={t(`dashboard.${device.status.toLowerCase()}`, device.status)} size="small" color={getStatusColor(device.status)} sx={{ fontWeight: 600 }} /></TableCell>
                      <TableCell color="text.secondary">{device.deviceLocation || '-'}</TableCell>
                      <TableCell align="right">
                        <Box sx={{ display: 'flex', gap: 0.5, justifyContent: 'flex-end' }}>
                          <Button size="small" variant="outlined" color="success" onClick={() => navigate(`/devices/${device.id}`)} sx={{ textTransform: 'none' }}>{t('devices.view')}</Button>
                          {canUpdate && <Button size="small" variant="outlined" color="primary" onClick={() => navigate(`/devices/${device.id}/edit`)} sx={{ textTransform: 'none' }}>{t('devices.edit')}</Button>}
                          {canDelete && <Button size="small" variant="outlined" color="error" onClick={() => handleDelete(device.id, device.deviceName)} sx={{ textTransform: 'none' }}>{t('devices.delete')}</Button>}
                        </Box>
                      </TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </TableContainer>
          </GlassCard>
        </>
      )}

      <ConfirmModal
        open={confirmState.open}
        title={t("devices.delete")}
        content={`Are you sure you want to delete device "${confirmState.name}"? This action cannot be undone.`}
        confirmText={t("devices.delete")}
        cancelText={t("rules.cancel")}
        confirmColor="error"
        onConfirm={confirmDelete}
        onCancel={() => setConfirmState({ open: false, id: '', name: '' })}
      />
    </Box>
  );
}

