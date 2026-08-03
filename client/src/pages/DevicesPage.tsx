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
    <Box>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 3 }}>
        <Typography variant="h4" sx={{ fontWeight: 700 }}>{t('devices.title')}</Typography>
        {canCreate && (
          <Button
            variant="contained"
            color="primary"
            startIcon={<AddIcon />}
            onClick={() => navigate('/devices/new')}
          >
            New Device
          </Button>
        )}
      </Box>

      {/* Filters */}
      <Box sx={{ display: 'flex', gap: 2, mb: 3 }}>
        <TextField
          label={t("devices.search")}
          variant="outlined"
          size="small"
          value={search}
          onChange={(e) => setSearch(e.target.value)}
          sx={{ flex: 1, maxWidth: 400 }}
        />
        <TextField
          select
          label={t("devices.status")}
          variant="outlined"
          size="small"
          value={statusFilter}
          onChange={(e) => setStatusFilter(e.target.value)}
          sx={{ minWidth: 150 }}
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
        <TableContainer component={Paper} elevation={2}>
          <Table sx={{ minWidth: 650 }} aria-label="devices table">
            <TableHead sx={{ backgroundColor: 'background.default' }}>
              <TableRow>
                <TableCell sx={{ fontWeight: 600 }}>{t("devices.table.name")}</TableCell>
                <TableCell sx={{ fontWeight: 600 }}>{t("devices.table.type")}</TableCell>
                <TableCell sx={{ fontWeight: 600 }}>{t("devices.table.manufacturer")}</TableCell>
                <TableCell sx={{ fontWeight: 600 }}>{t("devices.table.model")}</TableCell>
                <TableCell sx={{ fontWeight: 600 }}>Status</TableCell>
                <TableCell sx={{ fontWeight: 600 }}>{t("devices.table.location")}</TableCell>
                <TableCell sx={{ fontWeight: 600 }} align="right">{t("devices.table.actions")}</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {devices.length === 0 ? (
                <TableRow>
                  <TableCell colSpan={7} align="center" sx={{ py: 4, color: 'text.secondary' }}>{t("devices.noDevices")}</TableCell>
                </TableRow>
              ) : (
                devices.map((device) => (
                  <TableRow
                    key={device.id}
                    sx={{ '&:last-child td, &:last-child th': { border: 0 }, '&:hover': { backgroundColor: 'action.hover' } }}
                  >
                    <TableCell component="th" scope="row" sx={{ fontWeight: 600 }}>
                      {device.deviceName}
                    </TableCell>
                    <TableCell color="text.secondary">{device.deviceTypeId}</TableCell>
                    <TableCell color="text.secondary">{device.manufacturer}</TableCell>
                    <TableCell color="text.secondary">{device.model}</TableCell>
                    <TableCell>
                      <Chip
                        label={t(`dashboard.${device.status.toLowerCase()}`, device.status)}
                        size="small"
                        color={getStatusColor(device.status)}
                        sx={{ fontWeight: 600 }}
                      />
                    </TableCell>
                    <TableCell color="text.secondary">{device.deviceLocation || '-'}</TableCell>
                    <TableCell align="right">
                      <Box sx={{ display: 'flex', gap: 1, justifyContent: 'flex-end' }}>
                        <Button
                          size="small"
                          variant="outlined"
                          color="success"
                          onClick={() => navigate(`/devices/${device.id}`)}
                        >
                          View
                        </Button>
                        {canUpdate && (
                          <Button
                            size="small"
                            variant="outlined"
                            color="primary"
                            onClick={() => navigate(`/devices/${device.id}/edit`)}
                          >
                            Edit
                          </Button>
                        )}
                        {canDelete && (
                          <Button
                            size="small"
                            variant="outlined"
                            color="error"
                            onClick={() => handleDelete(device.id, device.deviceName)}
                          >
                            Delete
                          </Button>
                        )}
                      </Box>
                    </TableCell>
                  </TableRow>
                ))
              )}
            </TableBody>
          </Table>
        </TableContainer>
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
