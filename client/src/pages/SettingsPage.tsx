import React, { useState, useEffect } from 'react';
import { useTranslation } from 'react-i18next';
import { useNavigate } from 'react-router-dom';
import { Box, Typography, Paper, TextField, Button, Alert, CircularProgress } from '@mui/material';
import ArrowBackIcon from '@mui/icons-material/ArrowBack';
import { useAuth } from '../auth/AuthContext';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { api } from '../api/client';
import MapSettingsCard from '../components/MapSettingsCard';

export default function SettingsPage() {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const { user } = useAuth();
  const [name, setName] = useState(user?.displayName || '');
  const [email, setEmail] = useState(user?.email || '');
  const [currentPassword, setCurrentPassword] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [confirmPassword, setConfirmPassword] = useState('');
  const [success, setSuccess] = useState(false);
  const [error, setError] = useState('');

  const handleSave = () => {
    if (newPassword && newPassword !== confirmPassword) {
      setError('Passwords do not match');
      return;
    }
    setSuccess(true);
    setTimeout(() => setSuccess(false), 3000);
  };

  return (
    <Box sx={{ px: { xs: 2, sm: 3 }, maxWidth: 600, mx: 'auto' }}>
      <Box sx={{ display: 'flex', alignItems: 'center', gap: 1.5, mb: 3 }}>
        <Box onClick={() => navigate(-1)} sx={{ cursor: 'pointer', display: 'flex', alignItems: 'center', gap: 0.5 }}>
          <ArrowBackIcon fontSize="small" />
        </Box>
        <Typography variant="h5" sx={{ fontWeight: 700, fontSize: { xs: '1.1rem', sm: '1.25rem' } }}>
          {t('nav.settings', 'Settings')}
        </Typography>
      </Box>

      {success && <Alert severity="success" sx={{ mb: 2 }}>Settings saved successfully</Alert>}
      {error && <Alert severity="error" sx={{ mb: 2 }}>{error}</Alert>}

      <Paper elevation={0} sx={{ p: { xs: 2, sm: 3 }, border: '1px solid', borderColor: 'divider', borderRadius: 2, mb: 2 }}>
        <Typography variant="subtitle1" sx={{ fontWeight: 600, mb: 2 }}>Account Information</Typography>
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
          <TextField label="Display Name" size="small" value={name} onChange={(e) => setName(e.target.value)} fullWidth />
          <TextField label="Email" size="small" value={email} onChange={(e) => setEmail(e.target.value)} fullWidth disabled />
        </Box>
      </Paper>

      <Paper elevation={0} sx={{ p: { xs: 2, sm: 3 }, border: '1px solid', borderColor: 'divider', borderRadius: 2, mb: 2 }}>
        <Typography variant="subtitle1" sx={{ fontWeight: 600, mb: 2 }}>Change Password</Typography>
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
          <TextField label="Current Password" size="small" type="password" value={currentPassword} onChange={(e) => setCurrentPassword(e.target.value)} fullWidth />
          <TextField label="New Password" size="small" type="password" value={newPassword} onChange={(e) => setNewPassword(e.target.value)} fullWidth />
          <TextField label="Confirm New Password" size="small" type="password" value={confirmPassword} onChange={(e) => setConfirmPassword(e.target.value)} fullWidth />
        </Box>
      </Paper>

      <Button variant="contained" onClick={handleSave} sx={{ width: '100%' }}>
        Save Changes
      </Button>

      <PollingSettings />
      <MapSettingsCard />
    </Box>
  );
}

function PollingSettings() {
  const queryClient = useQueryClient();
  const { data: config, isLoading } = useQuery({
    queryKey: ['pollingConfig'],
    queryFn: () => api.getPollingConfig(),
  });
  const [form, setForm] = useState<any>(null);
  const [saving, setSaving] = useState(false);
  const [saved, setSaved] = useState(false);

  useEffect(() => {
    if (config && !form) setForm(config);
  }, [config, form]);

  const handleSave = async () => {
    setSaving(true);
    try {
      await api.updatePollingConfig(form);
      queryClient.invalidateQueries({ queryKey: ['pollingConfig'] });
      setSaved(true);
      setTimeout(() => setSaved(false), 3000);
    } finally {
      setSaving(false);
    }
  };

  if (isLoading || !form) return <CircularProgress size={20} />;

  return (
    <Paper elevation={0} sx={{ p: { xs: 2, sm: 3 }, border: '1px solid', borderColor: 'divider', borderRadius: 2, mb: 2, mt: 3 }}>
      <Typography variant="subtitle1" sx={{ fontWeight: 600, mb: 2 }}>
        📡 Telemetry Polling Configuration
      </Typography>
      <Typography variant="caption" color="text.secondary" sx={{ mb: 2, display: 'block' }}>
        Configure how frequently ETOP polls the satellite device for telemetry data.
      </Typography>

      <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', sm: '1fr 1fr' }, gap: 2, mb: 2 }}>
        <TextField label="Idle Poll (seconds)" type="number" size="small" value={form.idlePollSeconds} onChange={e => setForm({ ...form, idlePollSeconds: parseInt(e.target.value) || 900 })} helperText="Default: 900 (15 min)" />
        <TextField label="Active Call Poll (seconds)" type="number" size="small" value={form.activeCallPollSeconds} onChange={e => setForm({ ...form, activeCallPollSeconds: parseInt(e.target.value) || 5 })} helperText="Default: 5" />
        <TextField label="Signal Quality Idle (s)" type="number" size="small" value={form.csqIdleSeconds} onChange={e => setForm({ ...form, csqIdleSeconds: parseInt(e.target.value) || 900 })} helperText="Default: 900 (15 min)" />
        <TextField label="Signal Quality Active (s)" type="number" size="small" value={form.csqActiveSeconds} onChange={e => setForm({ ...form, csqActiveSeconds: parseInt(e.target.value) || 5 })} helperText="Default: 5" />
        <TextField label="Network Registration (s)" type="number" size="small" value={form.cregSeconds} onChange={e => setForm({ ...form, cregSeconds: parseInt(e.target.value) || 1800 })} helperText="Default: 1800 (30 min)" />
        <TextField label="SIM Status (s)" type="number" size="small" value={form.cpinSeconds} onChange={e => setForm({ ...form, cpinSeconds: parseInt(e.target.value) || 3600 })} helperText="Default: 3600 (60 min)" />
        <TextField label="Device Info (s)" type="number" size="small" value={form.deviceInfoSeconds} onChange={e => setForm({ ...form, deviceInfoSeconds: parseInt(e.target.value) || 3600 })} helperText="Default: 3600 (60 min)" />
      </Box>

      {saved && <Alert severity="success" sx={{ mb: 2 }}>Settings saved</Alert>}

      <Button variant="contained" onClick={handleSave} disabled={saving} sx={{ width: '100%' }}>
        {saving ? 'Saving...' : 'Save Polling Settings'}
      </Button>
    </Paper>
  );
}
