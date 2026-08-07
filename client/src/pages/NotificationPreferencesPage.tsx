import React, { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { useNotificationPreferences, useCreateNotificationPreference, useUpdateNotificationPreference, useDeleteNotificationPreference } from '../hooks/useRules';
import { NotificationPreference } from '../api/types';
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
  FormControl,
  InputLabel,
  Select,
  Card,
  CardContent,
  CardActions,
  CircularProgress,
  useTheme,
  alpha,
} from '@mui/material';
import AddIcon from '@mui/icons-material/Add';
import GlassCard from '../components/GlassCard';

export default function NotificationPreferencesPage() {
  const { t } = useTranslation();
  const { hasPermission } = useAuth();
  const { data: prefs, isLoading } = useNotificationPreferences();
  const createPref = useCreateNotificationPreference();
  const updatePref = useUpdateNotificationPreference();
  const deletePref = useDeleteNotificationPreference();
  const [confirmState, setConfirmState] = useState({ open: false, id: '', name: '' });
  const [editingPref, setEditingPref] = useState<NotificationPreference | null>(null);
  const [showCreate, setShowCreate] = useState(false);
  const [form, setForm] = useState({
    channel: 'Console', recipient: 'admin@etop.local', ruleId: '', severityFilter: '',
  });
  const canCreate = hasPermission('alarm:create');
  const canUpdate = hasPermission('alarm:update');
  const canDelete = hasPermission('alarm:delete');

  const handleSubmit = async () => {
    const payload = {
      ...form,
      ruleId: form.ruleId || null,
      severityFilter: form.severityFilter || null,
      isEnabled: true,
    };
    if (editingPref) {
      await updatePref.mutateAsync({ id: editingPref.id, updates: payload });
      setEditingPref(null);
    } else {
      await createPref.mutateAsync(payload);
      setShowCreate(false);
    }
    setForm({ channel: 'Console', recipient: 'admin@etop.local', ruleId: '', severityFilter: '' });
  };

  const handleDelete = (id: string, name: string) => {
    setConfirmState({ open: true, id, name });
  };

  const confirmDelete = async () => {
    if (confirmState.id) {
      await deletePref.mutateAsync(confirmState.id);
      setConfirmState({ open: false, id: '', name: '' });
    }
  };

  if (isLoading) return <Box sx={{ color: 'text.secondary', p: 3 }}>{t('notifications.loading')}</Box>;

  return (
    <Box sx={{ px: { xs: 2, sm: 3 }, pb: 6 }}>
      {/* Premium PageHeader */}
      <Box sx={{ mb: { xs: 3, sm: 4 }, display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexDirection: { xs: 'column', sm: 'row' }, gap: 2 }}>
        <Box>
          <Typography variant="h4" sx={{ fontWeight: 800, fontSize: { xs: '1.5rem', sm: '2rem' } }}>{t('nav.notifications')}</Typography>
          <Typography variant="body2" color="text.secondary" sx={{ mt: 0.5, fontWeight: 500 }}>{t('notifications.subtitle')}</Typography>
        </Box>
        {canCreate && <Button variant="contained" startIcon={<AddIcon />} onClick={() => setShowCreate(true)} sx={{ borderRadius: 2, fontWeight: 700, px: 3, width: { xs: '100%', sm: 'auto' } }}>{t('notifications.newPreference')}</Button>}
      </Box>

      {(showCreate || editingPref) && (
        <Paper sx={{ p: { xs: 2, sm: 3 }, mb: 3, border: '1px solid', borderColor: 'divider' }}>
          <Typography variant="h6" sx={{ mb: 2, fontWeight: 600, fontSize: { xs: '1rem', sm: '1.25rem' } }}>{editingPref ? 'Edit Preference' : 'Create Preference'}</Typography>
          <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', sm: '1fr 1fr', md: '1fr 1fr 1fr' }, gap: 2 }}>
            <FormControl size="small" fullWidth>
              <InputLabel>{t('notifications.channel')}</InputLabel>
              <Select
                value={form.channel}
                label={t('notifications.channel')}
                onChange={e => setForm({ ...form, channel: e.target.value })}
              >
                <MenuItem value="Console">Console</MenuItem>
                <MenuItem value="Webhook">Webhook</MenuItem>
                <MenuItem value="Email">Email</MenuItem>
                <MenuItem value="Slack">Slack</MenuItem>
              </Select>
            </FormControl>
            <TextField
              label={t('notifications.recipient')}
              value={form.recipient}
              onChange={e => setForm({ ...form, recipient: e.target.value })}
              size="small"
              fullWidth
            />
            <TextField
              label={t('notifications.ruleId')}
              value={form.ruleId}
              onChange={e => setForm({ ...form, ruleId: e.target.value })}
              placeholder="e.g. LOW_RSSI"
              size="small"
              fullWidth
            />
            <FormControl size="small" fullWidth>
              <InputLabel>{t('notifications.severityFilter')}</InputLabel>
              <Select
                value={form.severityFilter}
                label={t('notifications.severityFilter')}
                onChange={e => setForm({ ...form, severityFilter: e.target.value })}
              >
                <MenuItem value="">{t('notifications.allSeverities')}</MenuItem>
                <MenuItem value="Critical">{t('notifications.criticalOnly')}</MenuItem>
                <MenuItem value="High">{t('notifications.highPlus')}</MenuItem>
                <MenuItem value="Medium">{t('notifications.mediumPlus')}</MenuItem>
              </Select>
            </FormControl>
          </Box>
          <Box sx={{ display: 'flex', gap: 1, mt: 2, flexDirection: { xs: 'column', sm: 'row' } }}>
            <Button variant="contained" onClick={handleSubmit} sx={{ width: { xs: '100%', sm: 'auto' } }} size="small">
              {editingPref ? 'Update' : 'Create'}
            </Button>
            <Button variant="outlined" onClick={() => { setShowCreate(false); setEditingPref(null); }} sx={{ width: { xs: '100%', sm: 'auto' } }} size="small">
              {t('notifications.cancel')}
            </Button>
          </Box>
        </Paper>
      )}

      {/* Mobile card layout */}
      <Box sx={{ display: { xs: 'flex', md: 'none' }, flexDirection: 'column', gap: 2, mb: 3 }}>
        {prefs?.map((pref) => (
          <GlassCard key={pref.id}>
            <CardContent>
              <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 1 }}>
                <Chip label={pref.channel} color="primary" size="small" sx={{ fontWeight: 700 }} />
                <Chip label={pref.isEnabled ? t('notifications.enabled') : t('notifications.disabled')} size="small" color={pref.isEnabled ? 'success' : 'default'} sx={{ fontWeight: 700 }} />
              </Box>
              <Typography variant="body2" sx={{ fontWeight: 600, mb: 0.5 }}>{pref.recipient}</Typography>
              {pref.severityFilter && <Typography variant="caption" color="text.secondary">{t('rules.severity')}: {pref.severityFilter}</Typography>}
            </CardContent>
            <CardActions sx={{ px: 2, pb: 2, pt: 0, gap: 1 }}>
              {canUpdate && <Button size="small" variant="outlined" onClick={() => { setEditingPref(pref); setForm({ channel: pref.channel, recipient: pref.recipient, ruleId: pref.ruleId || '', severityFilter: pref.severityFilter || '' }); setShowCreate(true); }} sx={{ flex: 1, borderRadius: 2 }}>{t('common.edit')}</Button>}
              {canDelete && <Button size="small" variant="outlined" color="error" onClick={() => setConfirmState({ open: true, id: pref.id, name: pref.recipient })} sx={{ flex: 1, borderRadius: 2 }}>{t('common.delete')}</Button>}
            </CardActions>
          </GlassCard>
        ))}
      </Box>

      {/* Desktop table wrapped in GlassCard */}
      <GlassCard sx={{ display: { xs: 'none', md: 'block' }, overflow: 'hidden' }}>
        <TableContainer>
          <Table sx={{ minWidth: { xs: 380, sm: 550 } }}>
            <TableHead sx={{ '& th': { fontWeight: 700, borderBottom: '2px solid', borderColor: 'divider' } }}>
              <TableRow>
                <TableCell sx={{ fontWeight: 600, fontSize: { xs: '0.75rem', sm: '0.875rem' } }}>{t('notifications.table.channel')}</TableCell>
                <TableCell sx={{ fontWeight: 600, fontSize: { xs: '0.75rem', sm: '0.875rem' } }}>{t('notifications.table.recipient')}</TableCell>
                <TableCell sx={{ fontWeight: 600, fontSize: { xs: '0.75rem', sm: '0.875rem' }, display: { xs: 'none', md: 'table-cell' } }}>{t('notifications.table.rule')}</TableCell>
                <TableCell sx={{ fontWeight: 600, fontSize: { xs: '0.75rem', sm: '0.875rem' }, display: { xs: 'none', lg: 'table-cell' } }}>{t('notifications.table.severity')}</TableCell>
                <TableCell sx={{ fontWeight: 600, fontSize: { xs: '0.75rem', sm: '0.875rem' } }}>{t('notifications.table.status')}</TableCell>
                <TableCell sx={{ fontWeight: 600, fontSize: { xs: '0.75rem', sm: '0.875rem' } }} align="right">Actions</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {prefs?.map((pref) => (
                <TableRow key={pref.id} sx={{ '&:last-child td, &:last-child th': { border: 0 }, '&:hover': { backgroundColor: 'action.hover' } }}>
                  <TableCell sx={{ fontSize: { xs: '0.8rem', sm: '0.875rem' } }}>{pref.channel}</TableCell>
                  <TableCell sx={{ fontSize: { xs: '0.8rem', sm: '0.875rem' } }}>{pref.recipient}</TableCell>
                  <TableCell sx={{ display: { xs: 'none', md: 'table-cell' }, fontSize: { xs: '0.75rem', sm: '0.875rem' } }}>{pref.ruleId || t('dashboard.active')}</TableCell>
                  <TableCell sx={{ display: { xs: 'none', lg: 'table-cell' }, fontSize: { xs: '0.75rem', sm: '0.875rem' } }}>{pref.severityFilter || t('notifications.allSeverities')}</TableCell>
                  <TableCell>
                    <Chip
                      label={pref.isEnabled ? t('notifications.enabled') : t('notifications.disabled')}
                      size="small"
                      color={pref.isEnabled ? 'success' : 'error'}
                      sx={{ fontWeight: 600, fontSize: { xs: '0.65rem', sm: '0.75rem' } }}
                    />
                  </TableCell>
                  <TableCell align="right">
                    <Box sx={{ display: 'flex', gap: 0.5, justifyContent: 'flex-end', flexDirection: { xs: 'column', sm: 'row' } }}>
                      {canUpdate && (
                        <Button size="small" variant="outlined" onClick={() => { setEditingPref(pref); setShowCreate(false); }} sx={{ fontSize: { xs: '0.7rem', sm: '0.8rem' }, minWidth: 0, px: 1 }}>
                          {t('devices.edit')}
                        </Button>
                      )}
                      {canDelete && (
                        <Button size="small" variant="outlined" color="error" onClick={() => handleDelete(pref.id, pref.recipient)} sx={{ fontSize: { xs: '0.7rem', sm: '0.8rem' }, minWidth: 0, px: 1 }}>
                          {t('devices.delete')}
                        </Button>
                      )}
                    </Box>
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </TableContainer>
      </GlassCard>

      <ConfirmModal
        open={confirmState.open}
        title={t("dashboard.delete")}
        content={`Are you sure you want to delete this preference for user "${confirmState.name}"?`}
        confirmText={t("dashboard.delete")}
        cancelText={t("rules.cancel")}
        confirmColor="error"
        onConfirm={confirmDelete}
        onCancel={() => setConfirmState({ open: false, id: '', name: '' })}
      />
    </Box>
  );
}
