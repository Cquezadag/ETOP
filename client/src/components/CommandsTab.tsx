import React, { useState } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { api } from '../api/client';
import { CommandHistory } from '../api/types';
import {
  Box,
  Typography,
  Button,
  TextField,
  Paper,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Chip,
  Alert,
  CircularProgress,
} from '@mui/material';

const statusColors: Record<string, "default" | "primary" | "secondary" | "error" | "info" | "success" | "warning"> = {
  Pending: 'default',
  Queued: 'secondary',
  Dispatched: 'info',
  InProgress: 'info',
  Completed: 'success',
  Failed: 'error',
  TimedOut: 'warning',
  Cancelled: 'default',
};

const PRESET_COMMANDS = [
  { type: 'GET_STATUS', label: 'Get Status', description: 'Get device status (RSSI, battery, GPS, alarms)' },
  { type: 'GET_TELEMETRY', label: 'Get Telemetry', description: 'Get latest telemetry data' },
  { type: 'GET_RSSI', label: 'Get RSSI', description: 'Get signal strength' },
  { type: 'GET_BATTERY', label: 'Get Battery', description: 'Get battery level' },
  { type: 'GET_GPS', label: 'Get GPS', description: 'Get GPS coordinates' },
  { type: 'GET_ALARMS', label: 'Get Alarms', description: 'Get active alarms' },
  { type: 'RESTART', label: 'Restart', description: 'Restart the device' },
];

export default function CommandsTab({ deviceId, canExecute = true }: { deviceId: string; canExecute?: boolean }) {
  const queryClient = useQueryClient();
  const [selectedCommand, setSelectedCommand] = useState('');
  const [customParams, setCustomParams] = useState('');
  const [resultMessage, setResultMessage] = useState<{ type: 'success' | 'error'; text: string } | null>(null);

  const { data: commands, isLoading } = useQuery({
    queryKey: ['commands', deviceId],
    queryFn: () => api.getDeviceCommands(deviceId, 50),
    refetchInterval: 5000,
  });

  const sendCommandMutation = useMutation({
    mutationFn: ({ commandType, parameters }: { commandType: string; parameters?: Record<string, any> }) =>
      api.sendCommand(deviceId, commandType, parameters),
    onSuccess: (result) => {
      queryClient.invalidateQueries({ queryKey: ['commands', deviceId] });
      if (result.success) {
        setResultMessage({ type: 'success', text: result.output || 'Command executed successfully' });
      } else {
        setResultMessage({ type: 'error', text: result.error || 'Command failed' });
      }
      setTimeout(() => setResultMessage(null), 5000);
    },
    onError: (error: any) => {
      setResultMessage({ type: 'error', text: error.message || 'Failed to send command' });
      setTimeout(() => setResultMessage(null), 5000);
    },
  });

  const handleSendCommand = () => {
    if (!selectedCommand) return;
    let params: Record<string, any> | undefined;
    if (customParams.trim()) {
      try {
        params = JSON.parse(customParams);
      } catch {
        setResultMessage({ type: 'error', text: 'Invalid JSON parameters' });
        setTimeout(() => setResultMessage(null), 3000);
        return;
      }
    }
    sendCommandMutation.mutate({ commandType: selectedCommand, parameters: params });
  };

  return (
    <Box>
      {/* Execute Command */}
      {canExecute && (
        <Paper elevation={2} sx={{ p: { xs: 2, sm: 3 }, mb: 3, border: '1px solid', borderColor: 'divider' }}>
          <Typography variant="h6" sx={{ mb: 2, fontWeight: 600, fontSize: { xs: '1rem', sm: '1.25rem' } }}>Execute Command</Typography>

          <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr 1fr', sm: 'repeat(3, 1fr)', md: 'repeat(4, 1fr)' }, gap: 1, mb: 2 }}>
            {PRESET_COMMANDS.map(cmd => (
              <Button
                key={cmd.type}
                variant={selectedCommand === cmd.type ? 'contained' : 'outlined'}
                size="small"
                onClick={() => { setSelectedCommand(cmd.type); setCustomParams(''); }}
                sx={{
                  textAlign: 'left',
                  textTransform: 'none',
                  p: 1,
                  minHeight: 50,
                  flexDirection: 'column',
                  alignItems: 'flex-start',
                }}
              >
                <Typography variant="caption" sx={{ fontWeight: 600, fontSize: { xs: '0.7rem', sm: '0.75rem' } }}>{cmd.label}</Typography>
                <Typography variant="caption" color="text.secondary" sx={{ fontSize: { xs: '0.6rem', sm: '0.65rem' }, display: { xs: 'none', sm: 'block' } }}>{cmd.description}</Typography>
              </Button>
            ))}
          </Box>

          <Box sx={{ display: 'flex', gap: 2, flexDirection: { xs: 'column', sm: 'row' }, alignItems: { xs: 'stretch', sm: 'flex-end' } }}>
            <TextField
              label="Command Type"
              size="small"
              value={selectedCommand}
              onChange={e => setSelectedCommand(e.target.value)}
              placeholder="e.g. GET_STATUS, ECHO, SET_RSSI"
              sx={{ flex: 1 }}
            />
            <TextField
              label="Parameters (JSON, optional)"
              size="small"
              value={customParams}
              onChange={e => setCustomParams(e.target.value)}
              placeholder='{"Message": "hello"} or "hello world"'
              sx={{ flex: 1 }}
            />
            <Button
              variant="contained"
              onClick={handleSendCommand}
              disabled={!selectedCommand || sendCommandMutation.isPending}
              sx={{ minWidth: 100 }}
            >
              {sendCommandMutation.isPending ? <CircularProgress size={20} /> : 'Send'}
            </Button>
          </Box>

          {resultMessage && (
            <Alert severity={resultMessage.type} sx={{ mt: 2 }}>
              {resultMessage.text}
            </Alert>
          )}
        </Paper>
      )}

      {/* Command History */}
      <Paper elevation={2} sx={{ p: { xs: 2, sm: 3 }, border: '1px solid', borderColor: 'divider' }}>
        <Typography variant="h6" sx={{ mb: 2, fontWeight: 600, fontSize: { xs: '1rem', sm: '1.25rem' } }}>Command History</Typography>

        {isLoading ? (
          <Box sx={{ display: 'flex', justifyContent: 'center', p: 3 }}>
            <CircularProgress />
          </Box>
        ) : !commands || commands.length === 0 ? (
          <Typography variant="body2" color="text.secondary" sx={{ textAlign: 'center', p: 3 }}>
            No commands sent yet. Use the form above to send your first command.
          </Typography>
        ) : (
          <Box sx={{ maxHeight: 500, overflowY: 'auto' }}>
            <TableContainer>
              <Table size="small">
                <TableHead>
                  <TableRow>
                    <TableCell sx={{ fontWeight: 600, fontSize: { xs: '0.7rem', sm: '0.75rem' } }}>Command</TableCell>
                    <TableCell sx={{ fontWeight: 600, fontSize: { xs: '0.7rem', sm: '0.75rem' } }}>Status</TableCell>
                    <TableCell sx={{ fontWeight: 600, fontSize: { xs: '0.7rem', sm: '0.75rem' }, display: { xs: 'none', md: 'table-cell' } }}>Sent</TableCell>
                    <TableCell sx={{ fontWeight: 600, fontSize: { xs: '0.7rem', sm: '0.75rem' }, display: { xs: 'none', lg: 'table-cell' } }}>Duration</TableCell>
                    <TableCell sx={{ fontWeight: 600, fontSize: { xs: '0.7rem', sm: '0.75rem' } }}>Result</TableCell>
                  </TableRow>
                </TableHead>
                <TableBody>
                  {commands.map((cmd: CommandHistory) => (
                    <TableRow key={cmd.id}>
                      <TableCell sx={{ fontSize: { xs: '0.75rem', sm: '0.875rem' }, fontWeight: 500 }}>{cmd.commandType}</TableCell>
                      <TableCell>
                        <Chip
                          label={cmd.status}
                          size="small"
                          color={statusColors[cmd.status] || 'default'}
                          sx={{ fontSize: { xs: '0.65rem', sm: '0.75rem' }, fontWeight: 500 }}
                        />
                      </TableCell>
                      <TableCell sx={{ color: 'text.secondary', fontSize: { xs: '0.7rem', sm: '0.8rem' }, display: { xs: 'none', md: 'table-cell' } }}>
                        {new Date(cmd.sentAt).toLocaleString()}
                      </TableCell>
                      <TableCell sx={{ color: 'text.secondary', fontSize: { xs: '0.7rem', sm: '0.8rem' }, display: { xs: 'none', lg: 'table-cell' } }}>
                        {cmd.executionTime?.totalSeconds != null ? `${cmd.executionTime.totalSeconds.toFixed(1)}s` : '-'}
                      </TableCell>
                      <TableCell sx={{ maxWidth: { xs: 150, sm: 300 } }}>
                        {cmd.resultOutput && (
                          <Typography variant="caption" color="success.main" sx={{ fontFamily: 'monospace', display: 'block', overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap', fontSize: { xs: '0.65rem', sm: '0.75rem' } }}>
                            {cmd.resultOutput}
                          </Typography>
                        )}
                        {cmd.errorMessage && (
                          <Typography variant="caption" color="error.main" sx={{ fontFamily: 'monospace', display: 'block', fontSize: { xs: '0.65rem', sm: '0.75rem' } }}>
                            {cmd.errorMessage}
                          </Typography>
                        )}
                      </TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </TableContainer>
          </Box>
        )}
      </Paper>
    </Box>
  );
}
