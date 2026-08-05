import React, { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { useDevices, useDeleteDevice } from '../hooks/useDevices';
import { useAuth } from '../auth/AuthContext';
import { ConfirmModal } from '../components/ConfirmModal';
import {
  Box,
  Typography,
  Button,
  TextField,
  MenuItem,
  Paper,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Chip,
  CircularProgress,
  Alert,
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
    <Box sx={{ px: { xs: 2, sm: 3 } }}>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: { xs: 'flex-start', sm: 'center' }, mb: 3, flexDirection: { xs: 'column', sm: 'row' }, gap: 2 }}>
        <Typography variant="h4" sx={{ fontWeight: 700, fontSize: { xs: '1.5rem', sm: '2rem' } }}>{t('devices.title')}</Typography>
        {canCreate && (
          <Button
            variant="contained"
            color="primary"
            startIcon={<AddIcon />}
            onClick={() => navigate('/devices/new')}
            sx={{ width: { xs: '100%', sm: 'auto' } }}
            size="small"
          >
            New Device
          </Button>
        )}
      </Box>

      {/* Filters */}
      <Box sx={{ display: 'flex', gap: 2, mb: 3, flexDirection: { xs: 'column', sm: 'row' } }}>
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
          <Box sx={{ display: { xs: 'flex', md: 'none' }, flexDirection: 'column', gap: 2 }}>
            {devices.length === 0 ? (
              <Paper sx={{ p: 4, textAlign: 'center', color: 'text.secondary' }}>{t("devices.noDevices")}</Paper>
            ) : devices.map((device) => (
              <Paper key={device.id} elevation={1} sx={{ p: 2, border: '1px solid', borderColor: 'divider' }}>
                <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 1 }}>
                  <Typography variant="body1" sx={{ fontWeight: 600, fontSize: '0.9rem' }}>{device.deviceName}</Typography>
                  <Chip label={t(`dashboard.${device.status.toLowerCase()}`, device.status)} size="small" color={getStatusColor(device.status)} sx={{ fontWeight: 600, fontSize: '0.7rem' }} />
                </Box>
                {device.deviceLocation && (
                  <Typography variant="caption" color="text.secondary" sx={{ display: 'block', mb: 1 }}>{device.deviceLocation}</Typography>
                )}
                <Box sx={{ display: 'flex', gap: 1, mt: 1 }}>
                  <Button size="small" variant="contained" color="success" onClick={() => navigate(`/devices/${device.id}`)} sx={{ flex: 1, textTransform: 'none', fontSize: '0.8rem' }}>
                    {t("devices.table.view")}
                  </Button>
                  {canUpdate && (
                    <Button size="small" variant="outlined" color="primary" onClick={() => navigate(`/devices/${device.id}/edit`)} sx={{ flex: 1, textTransform: 'none', fontSize: '0.8rem' }}>
                      {t("devices.table.edit")}
                    </Button>
                  )}
                  {canDelete && (
                    <Button size="small" variant="outlined" color="error" onClick={() => handleDelete(device.id, device.deviceName)} sx={{ flex: 1, textTransform: 'none', fontSize: '0.8rem' }}>
                      {t("devices.table.delete")}
                    </Button>
                  )}
                </Box>
              </Paper>
            ))}
          </Box>

          {/* Table layout for desktop */}
          <TableContainer component={Paper} elevation={2} sx={{ overflowX: 'auto', display: { xs: 'none', md: 'block' } }}>
            <Table sx={{ minWidth: 600 }} aria-label="devices table">
              <TableHead sx={{ backgroundColor: 'background.default' }}>
                <TableRow>
                  <TableCell sx={{ fontWeight: 600 }}>{t("devices.table.name")}</TableCell>
                  <TableCell sx={{ fontWeight: 600 }}>{t("devices.table.type")}</TableCell>
                  <TableCell sx={{ fontWeight: 600, display: { lg: 'table-cell' } }}>{t("devices.table.manufacturer")}</TableCell>
                  <TableCell sx={{ fontWeight: 600, display: { lg: 'table-cell' } }}>{t("devices.table.model")}</TableCell>
                  <TableCell sx={{ fontWeight: 600 }}>Status</TableCell>
                  <TableCell sx={{ fontWeight: 600 }}>{t("devices.table.location")}</TableCell>
                  <TableCell sx={{ fontWeight: 600 }} align="right">{t("devices.table.actions")}</TableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {devices.length === 0 ? (
                  <TableRow><TableCell colSpan={7} align="center" sx={{ py: 4, color: 'text.secondary' }}>{t("devices.noDevices")}</TableCell></TableRow>
                ) : devices.map((device) => (
                  <TableRow key={device.id} sx={{ '&:last-child td, &:last-child th': { border: 0 }, '&:hover': { backgroundColor: 'action.hover' } }}>
                    <TableCell component="th" scope="row" sx={{ fontWeight: 600 }}>{device.deviceName}</TableCell>
                    <TableCell color="text.secondary">{device.deviceTypeId}</TableCell>
                    <TableCell sx={{ display: { lg: 'table-cell' } }} color="text.secondary">{device.manufacturer}</TableCell>
                    <TableCell sx={{ display: { lg: 'table-cell' } }} color="text.secondary">{device.model}</TableCell>
                    <TableCell><Chip label={t(`dashboard.${device.status.toLowerCase()}`, device.status)} size="small" color={getStatusColor(device.status)} sx={{ fontWeight: 600 }} /></TableCell>
                    <TableCell color="text.secondary">{device.deviceLocation || '-'}</TableCell>
                    <TableCell align="right">
                      <Box sx={{ display: 'flex', gap: 0.5, justifyContent: 'flex-end' }}>
                        <Button size="small" variant="outlined" color="success" onClick={() => navigate(`/devices/${device.id}`)} sx={{ textTransform: 'none' }}>View</Button>
                        {canUpdate && <Button size="small" variant="outlined" color="primary" onClick={() => navigate(`/devices/${device.id}/edit`)} sx={{ textTransform: 'none' }}>Edit</Button>}
                        {canDelete && <Button size="small" variant="outlined" color="error" onClick={() => handleDelete(device.id, device.deviceName)} sx={{ textTransform: 'none' }}>Delete</Button>}
                      </Box>
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </TableContainer>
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
