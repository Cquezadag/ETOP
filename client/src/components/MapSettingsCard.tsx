import { useState, useEffect } from 'react';
import { Box, Typography, Paper, TextField, Button, Alert, CircularProgress, FormControl, InputLabel, Select, MenuItem, Divider, Chip } from '@mui/material';
import MapIcon from '@mui/icons-material/Map';
import CheckCircleIcon from '@mui/icons-material/CheckCircle';
import ErrorIcon from '@mui/icons-material/Error';
import { MapConfiguration } from '../api/types';

const STORAGE_KEY = 'etop_map_config';

const defaultConfig: MapConfiguration = {
  provider: 'carto-dark',
  googleMapsApiKey: '',
  defaultLat: 0,
  defaultLng: 0,
  defaultZoom: 2,
  tileStyle: 'roadmap',
};

const providers = [
  { value: 'carto-dark', label: 'CARTO Dark (Free)', description: 'No API key required' },
  { value: 'openstreetmap', label: 'OpenStreetMap', description: 'No API key required' },
  { value: 'google-maps', label: 'Google Maps', description: 'Requires API key' },
];

const tileStyles = [
  { value: 'roadmap', label: 'Road Map' },
  { value: 'satellite', label: 'Satellite' },
  { value: 'terrain', label: 'Terrain' },
  { value: 'hybrid', label: 'Hybrid' },
];

function getStoredConfig(): MapConfiguration {
  try {
    const stored = localStorage.getItem(STORAGE_KEY);
    if (stored) {
      return { ...defaultConfig, ...JSON.parse(stored) };
    }
  } catch {}
  return defaultConfig;
}

function storeConfig(config: MapConfiguration) {
  localStorage.setItem(STORAGE_KEY, JSON.stringify(config));
}

export function getMapTileUrl(): string {
  const config = getStoredConfig();

  switch (config.provider) {
    case 'google-maps':
      if (!config.googleMapsApiKey) {
        return 'https://{s}.basemaps.cartocdn.com/dark_all/{z}/{x}/{y}{r}.png';
      }
      const lyrs = config.tileStyle === 'satellite' ? 's' :
                   config.tileStyle === 'terrain' ? 't' :
                   config.tileStyle === 'hybrid' ? 'y' : 'm';
      return `https://mt{s}.google.com/vt/lyrs=${lyrs}&x={x}&y={y}&z={z}&key=${config.googleMapsApiKey}`;
    case 'openstreetmap':
      return 'https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png';
    case 'carto-dark':
    default:
      return 'https://{s}.basemaps.cartocdn.com/dark_all/{z}/{x}/{y}{r}.png';
  }
}

export function getMapAttribution(): string {
  const config = getStoredConfig();
  switch (config.provider) {
    case 'google-maps':
      return '&copy; <a href="https://maps.google.com/">Google Maps</a>';
    case 'openstreetmap':
      return '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors';
    case 'carto-dark':
    default:
      return '&copy; <a href="https://carto.com/">CARTO</a>';
  }
}

export function getMapConfig(): MapConfiguration {
  return getStoredConfig();
}

export default function MapSettingsCard() {
  const [config, setConfig] = useState<MapConfiguration>(defaultConfig);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [saved, setSaved] = useState(false);
  const [testing, setTesting] = useState(false);
  const [testResult, setTestResult] = useState<{ valid: boolean; message: string } | null>(null);

  useEffect(() => {
    const stored = getStoredConfig();
    setConfig(stored);
    setLoading(false);
  }, []);

  const handleSave = () => {
    setSaving(true);
    storeConfig(config);
    setTimeout(() => {
      setSaving(false);
      setSaved(true);
      setTimeout(() => setSaved(false), 3000);
    }, 500);
  };

  const handleTestApiKey = async () => {
    if (!config.googleMapsApiKey) return;
    setTesting(true);
    setTestResult(null);
    try {
      const isValid = config.googleMapsApiKey.startsWith('AIza');
      setTestResult({
        valid: isValid,
        message: isValid ? 'API key format is valid' : 'Invalid format. Key should start with AIza',
      });
    } catch {
      setTestResult({ valid: false, message: 'Error validating key' });
    } finally {
      setTesting(false);
    }
  };

  if (loading) {
    return (
      <Paper elevation={0} sx={{ p: 3, border: '1px solid', borderColor: 'divider', borderRadius: 2, mb: 2, mt: 3 }}>
        <CircularProgress size={20} />
      </Paper>
    );
  }

  return (
    <Paper elevation={0} sx={{ p: { xs: 2, sm: 3 }, border: '1px solid', borderColor: 'divider', borderRadius: 2, mb: 2, mt: 3 }}>
      <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, mb: 2 }}>
        <MapIcon color="primary" />
        <Typography variant="subtitle1" sx={{ fontWeight: 600 }}>
          Map Configuration
        </Typography>
      </Box>
      <Typography variant="caption" color="text.secondary" sx={{ mb: 2, display: 'block' }}>
        Configure the map provider and settings for device visualization.
      </Typography>

      <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
        <FormControl fullWidth size="small">
          <InputLabel>Map Provider</InputLabel>
          <Select
            value={config.provider}
            label="Map Provider"
            onChange={(e) => setConfig({ ...config, provider: e.target.value as any })}
          >
            {providers.map((p) => (
              <MenuItem key={p.value} value={p.value}>
                <Box>
                  <Typography variant="body2">{p.label}</Typography>
                  <Typography variant="caption" color="text.secondary">{p.description}</Typography>
                </Box>
              </MenuItem>
            ))}
          </Select>
        </FormControl>

        {config.provider === 'google-maps' && (
          <Box>
            <TextField
              label="Google Maps API Key"
              size="small"
              fullWidth
              value={config.googleMapsApiKey}
              onChange={(e) => setConfig({ ...config, googleMapsApiKey: e.target.value })}
              placeholder="AIza..."
              helperText="Enter your Google Maps JavaScript API key"
              type="password"
            />
            <Box sx={{ display: 'flex', gap: 1, mt: 1 }}>
              <Button
                variant="outlined"
                size="small"
                onClick={handleTestApiKey}
                disabled={testing || !config.googleMapsApiKey}
                startIcon={testing ? <CircularProgress size={14} /> : null}
              >
                Test Key
              </Button>
              {testResult && (
                <Chip
                  icon={testResult.valid ? <CheckCircleIcon /> : <ErrorIcon />}
                  label={testResult.message}
                  color={testResult.valid ? 'success' : 'error'}
                  size="small"
                />
              )}
            </Box>
          </Box>
        )}

        {config.provider === 'google-maps' && (
          <FormControl fullWidth size="small">
            <InputLabel>Tile Style</InputLabel>
            <Select
              value={config.tileStyle}
              label="Tile Style"
              onChange={(e) => setConfig({ ...config, tileStyle: e.target.value as any })}
            >
              {tileStyles.map((s) => (
                <MenuItem key={s.value} value={s.value}>{s.label}</MenuItem>
              ))}
            </Select>
          </FormControl>
        )}

        <Divider sx={{ my: 1 }} />

        <Typography variant="caption" color="text.secondary">
          Default Map View
        </Typography>

        <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', sm: '1fr 1fr' }, gap: 2 }}>
          <TextField
            label="Default Latitude"
            type="number"
            size="small"
            value={config.defaultLat}
            onChange={(e) => setConfig({ ...config, defaultLat: parseFloat(e.target.value) || 0 })}
            slotProps={{ htmlInput: { step: 0.0001 } }}
          />
          <TextField
            label="Default Longitude"
            type="number"
            size="small"
            value={config.defaultLng}
            onChange={(e) => setConfig({ ...config, defaultLng: parseFloat(e.target.value) || 0 })}
            slotProps={{ htmlInput: { step: 0.0001 } }}
          />
          <TextField
            label="Default Zoom"
            type="number"
            size="small"
            value={config.defaultZoom}
            onChange={(e) => setConfig({ ...config, defaultZoom: parseInt(e.target.value) || 2 })}
            slotProps={{ htmlInput: { min: 1, max: 20 } }}
          />
        </Box>
      </Box>

      {saved && <Alert severity="success" sx={{ mt: 2 }}>Map settings saved. Refresh the page to apply changes.</Alert>}

      <Button variant="contained" onClick={handleSave} disabled={saving} sx={{ width: '100%', mt: 2 }}>
        {saving ? 'Saving...' : 'Save Map Settings'}
      </Button>
    </Paper>
  );
}
