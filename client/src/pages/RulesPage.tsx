import React, { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { useRules, useCreateRule, useUpdateRule, useDeleteRule } from '../hooks/useRules';
import { AlertRule } from '../api/types';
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
  Select,
  InputLabel,
  FormControl,
} from '@mui/material';
import AddIcon from '@mui/icons-material/Add';

const severityColors: Record<string, string> = {
  Critical: '#ef4444',
  High: '#f97316',
  Medium: '#eab308',
  Low: '#22c55e',
};

export default function RulesPage() {
  const { t } = useTranslation();
  const { hasPermission } = useAuth();
  const { data: rules, isLoading } = useRules();
  const createRule = useCreateRule();
  const updateRule = useUpdateRule();
  const deleteRule = useDeleteRule();
  const [confirmState, setConfirmState] = useState({ open: false, id: '', name: '' });
  const [editingRule, setEditingRule] = useState<AlertRule | null>(null);
  const [showCreate, setShowCreate] = useState(false);
  const [form, setForm] = useState({
    ruleId: '', name: '', description: '', streamName: '', metricName: '',
    operator: 'LessThan', threshold: 0, severity: 'Medium',
    isActive: true, duration: "00:01:00", deviceType: null as string | null
  });
  const canCreate = hasPermission('alarm:create');
  const canUpdate = hasPermission('alarm:update');
  const canDelete = hasPermission('alarm:delete');

  const handleSubmit = async () => {
    if (editingRule) {
      await updateRule.mutateAsync({ id: editingRule.id, updates: form });
      setEditingRule(null);
    } else {
      await createRule.mutateAsync(form);
      setShowCreate(false);
    }
    setForm({ ruleId: '', name: '', description: '', streamName: '', metricName: '', operator: 'LessThan', threshold: 0, severity: 'Medium', isActive: true, duration: "00:01:00", deviceType: null });
  };

  const handleDelete = (id: string, name: string) => {
    setConfirmState({ open: true, id, name });
  };

  const confirmDelete = async () => {
    if (confirmState.id) {
      await deleteRule.mutateAsync(confirmState.id);
      setConfirmState({ open: false, id: '', name: '' });
    }
  };

  if (isLoading) return <Box sx={{ color: 'text.secondary', p: 3 }}>{t("rules.loading")}</Box>;

  return (
    <Box sx={{ px: { xs: 0, sm: 0 } }}>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: { xs: 'flex-start', sm: 'center' }, mb: 3, flexDirection: { xs: 'column', sm: 'row' }, gap: 2 }}>
        <Typography variant="h4" sx={{ fontWeight: 700, fontSize: { xs: '1.5rem', sm: '2rem' } }}>{t('rules.title')}</Typography>
        {canCreate && (
          <Button
            variant="contained"
            color="primary"
            startIcon={<AddIcon />}
            onClick={() => { setShowCreate(true); setEditingRule(null); }}
            sx={{ width: { xs: '100%', sm: 'auto' } }}
            size="small"
          >
            {t('rules.newRule')}
          </Button>
        )}
      </Box>

      {(showCreate || editingRule) && (
        <Paper sx={{ p: { xs: 2, sm: 3 }, mb: 3, border: '1px solid', borderColor: 'divider' }}>
          <Typography variant="h6" sx={{ mb: 2, fontWeight: 600, fontSize: { xs: '1rem', sm: '1.25rem' } }}>{editingRule ? 'Edit Rule' : 'Create Rule'}</Typography>
          <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', sm: '1fr 1fr', md: '1fr 1fr 1fr' }, gap: 2 }}>
            <TextField
              label="Rule ID"
              value={form.ruleId}
              onChange={e => setForm({ ...form, ruleId: e.target.value })}
              size="small"
              fullWidth
            />
            <TextField
              label="Name"
              value={form.name}
              onChange={e => setForm({ ...form, name: e.target.value })}
              size="small"
              fullWidth
            />
            <TextField
              label="Description"
              value={form.description}
              onChange={e => setForm({ ...form, description: e.target.value })}
              size="small"
              fullWidth
            />
            <TextField
              label="Stream"
              value={form.streamName}
              onChange={e => setForm({ ...form, streamName: e.target.value })}
              size="small"
              fullWidth
            />
            <TextField
              label="Metric"
              value={form.metricName}
              onChange={e => setForm({ ...form, metricName: e.target.value })}
              size="small"
              fullWidth
            />
            <TextField
              label="Threshold"
              type="number"
              value={form.threshold}
              onChange={e => setForm({ ...form, threshold: parseFloat(e.target.value) })}
              size="small"
              fullWidth
            />
            <FormControl size="small" fullWidth>
              <InputLabel>Operator</InputLabel>
              <Select
                value={form.operator}
                label="Operator"
                onChange={e => setForm({ ...form, operator: e.target.value })}
              >
                <MenuItem value="LessThan">LessThan</MenuItem>
                <MenuItem value="GreaterThan">GreaterThan</MenuItem>
                <MenuItem value="Equals">Equals</MenuItem>
                <MenuItem value="NotEquals">NotEquals</MenuItem>
              </Select>
            </FormControl>
            <FormControl size="small" fullWidth>
              <InputLabel>Severity</InputLabel>
              <Select
                value={form.severity}
                label="Severity"
                onChange={e => setForm({ ...form, severity: e.target.value })}
              >
                <MenuItem value="Critical">Critical</MenuItem>
                <MenuItem value="High">High</MenuItem>
                <MenuItem value="Medium">Medium</MenuItem>
                <MenuItem value="Low">Low</MenuItem>
              </Select>
            </FormControl>
          </Box>
          <Box sx={{ display: 'flex', gap: 1, mt: 2, flexDirection: { xs: 'column', sm: 'row' } }}>
            <Button variant="contained" onClick={handleSubmit} sx={{ width: { xs: '100%', sm: 'auto' } }} size="small">
              {editingRule ? 'Update' : 'Create'}
            </Button>
            <Button variant="outlined" onClick={() => { setShowCreate(false); setEditingRule(null); }} sx={{ width: { xs: '100%', sm: 'auto' } }} size="small">
              {t("rules.cancel")}
            </Button>
          </Box>
        </Paper>
      )}

      <TableContainer component={Paper} elevation={2} sx={{ overflowX: 'auto' }}>
        <Table sx={{ minWidth: { xs: 500, sm: 650 } }}>
          <TableHead sx={{ backgroundColor: 'background.default' }}>
            <TableRow>
              <TableCell sx={{ fontWeight: 600, fontSize: { xs: '0.75rem', sm: '0.875rem' }, display: { xs: 'none', md: 'table-cell' } }}>Rule ID</TableCell>
              <TableCell sx={{ fontWeight: 600, fontSize: { xs: '0.75rem', sm: '0.875rem' } }}>Name</TableCell>
              <TableCell sx={{ fontWeight: 600, fontSize: { xs: '0.75rem', sm: '0.875rem' }, display: { xs: 'none', lg: 'table-cell' } }}>Stream/Metric</TableCell>
              <TableCell sx={{ fontWeight: 600, fontSize: { xs: '0.75rem', sm: '0.875rem' }, display: { xs: 'none', sm: 'table-cell' } }}>Condition</TableCell>
              <TableCell sx={{ fontWeight: 600, fontSize: { xs: '0.75rem', sm: '0.875rem' } }}>Severity</TableCell>
              <TableCell sx={{ fontWeight: 600, fontSize: { xs: '0.75rem', sm: '0.875rem' }, display: { xs: 'none', sm: 'table-cell' } }}>Status</TableCell>
              <TableCell sx={{ fontWeight: 600, fontSize: { xs: '0.75rem', sm: '0.875rem' } }} align="right">Actions</TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {rules?.map((rule) => (
              <TableRow key={rule.id} sx={{ '&:last-child td, &:last-child th': { border: 0 }, '&:hover': { backgroundColor: 'action.hover' } }}>
                <TableCell sx={{ display: { xs: 'none', md: 'table-cell' }, fontSize: { xs: '0.75rem', sm: '0.875rem' } }}>{rule.ruleId}</TableCell>
                <TableCell sx={{ fontWeight: 500, fontSize: { xs: '0.8rem', sm: '0.875rem' } }}>{rule.name}</TableCell>
                <TableCell sx={{ display: { xs: 'none', lg: 'table-cell' } }}>
                  <Typography variant="body2" sx={{ fontSize: { xs: '0.75rem', sm: '0.875rem' } }}>{rule.streamName}</Typography>
                  <Typography variant="caption" color="text.secondary" sx={{ fontSize: { xs: '0.65rem', sm: '0.75rem' } }}>{rule.metricName}</Typography>
                </TableCell>
                <TableCell sx={{ display: { xs: 'none', sm: 'table-cell' }, fontSize: { xs: '0.75rem', sm: '0.875rem' } }}>{rule.operator} {rule.threshold}</TableCell>
                <TableCell>
                  <Chip
                    label={rule.severity}
                    size="small"
                    sx={{
                      fontWeight: 600,
                      fontSize: { xs: '0.65rem', sm: '0.75rem' },
                      backgroundColor: `${severityColors[rule.severity]}20`,
                      color: severityColors[rule.severity],
                    }}
                  />
                </TableCell>
                <TableCell sx={{ display: { xs: 'none', sm: 'table-cell' } }}>
                  <Chip
                    label={rule.isActive ? 'Active' : 'Inactive'}
                    size="small"
                    color={rule.isActive ? 'success' : 'default'}
                    sx={{ fontWeight: 600, fontSize: { xs: '0.65rem', sm: '0.75rem' } }}
                  />
                </TableCell>
                <TableCell align="right">
                  <Box sx={{ display: 'flex', gap: 0.5, justifyContent: 'flex-end', flexDirection: { xs: 'column', sm: 'row' } }}>
                    {canUpdate && (
                      <Button size="small" variant="outlined" onClick={() => { setEditingRule(rule); setShowCreate(false); }} sx={{ fontSize: { xs: '0.7rem', sm: '0.8rem' }, minWidth: 0, px: 1 }}>
                        {t("rules.edit")}
                      </Button>
                    )}
                    {canDelete && (
                      <Button size="small" variant="outlined" color="error" onClick={() => handleDelete(rule.id, rule.name)} sx={{ fontSize: { xs: '0.7rem', sm: '0.8rem' }, minWidth: 0, px: 1 }}>
                        {t("rules.delete")}
                      </Button>
                    )}
                  </Box>
                </TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </TableContainer>

      <ConfirmModal
        open={confirmState.open}
        title={t("rules.delete")}
        content={`Are you sure you want to delete rule "${confirmState.name}"? This action cannot be undone.`}
        confirmText={t("rules.delete")}
        cancelText={t("rules.cancel")}
        confirmColor="error"
        onConfirm={confirmDelete}
        onCancel={() => setConfirmState({ open: false, id: '', name: '' })}
      />
    </Box>
  );
}
