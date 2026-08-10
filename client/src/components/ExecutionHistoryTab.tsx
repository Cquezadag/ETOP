import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { api } from '../api/client';
import { Box, Typography, Paper, Chip, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Button, Collapse } from '@mui/material';
import ExpandMoreIcon from '@mui/icons-material/ExpandMore';
import ExpandLessIcon from '@mui/icons-material/ExpandLess';

interface ExecutionHistoryTabProps {
  schedules: any[];
  canView: boolean;
}

const statusColors: Record<string, 'success' | 'error' | 'warning' | 'info' | 'default'> = {
  Completed: 'success',
  Failed: 'error',
  NoAnswer: 'warning',
  Busy: 'warning',
  Dialing: 'info',
  Active: 'info',
  Pending: 'default',
};

export default function ExecutionHistoryTab({ schedules, canView }: ExecutionHistoryTabProps) {
  const [expandedSchedule, setExpandedSchedule] = useState<string | null>(null);
  const [showStats, setShowStats] = useState<string | null>(null);

  const firstScheduleId = schedules[0]?.id;
  const { data: executions = [] } = useQuery({
    queryKey: ['scheduleExecutions', firstScheduleId],
    queryFn: () => api.getScheduleExecutions(firstScheduleId || '', 20),
    enabled: !!firstScheduleId && canView,
    refetchInterval: 15000,
  });

  const { data: stats } = useQuery({
    queryKey: ['scheduleStats', firstScheduleId],
    queryFn: () => api.getScheduleStats(firstScheduleId || ''),
    enabled: !!firstScheduleId && canView && showStats === firstScheduleId,
  });

  if (!canView || schedules.length === 0) return null;

  return (
    <Box sx={{ mt: 3 }}>
      <Typography variant="h6" sx={{ fontWeight: 600, fontSize: { xs: '0.95rem', sm: '1.1rem' }, mb: 2, display: 'flex', alignItems: 'center', gap: 1 }}>
        📊 Execution History
      </Typography>

      {/* Stats summary */}
      {firstScheduleId && (
        <Paper elevation={0} sx={{ p: 2, mb: 2, border: '1px solid', borderColor: 'divider', borderRadius: 3 }}>
          <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 1 }}>
            <Typography variant="body2" sx={{ fontWeight: 600 }}>{schedules[0]?.name}</Typography>
            <Button size="small" onClick={() => setShowStats(showStats === firstScheduleId ? null : firstScheduleId)} sx={{ fontSize: '0.7rem' }}>
              {showStats === firstScheduleId ? 'Hide Stats' : 'Show Stats'}
            </Button>
          </Box>
          <Collapse in={showStats === firstScheduleId}>
            {stats && (
              <Box sx={{ display: 'grid', gridTemplateColumns: 'repeat(4, 1fr)', gap: 2, mt: 1 }}>
                <Box sx={{ textAlign: 'center' }}>
                  <Typography variant="h5" sx={{ fontWeight: 700, color: 'primary.main' }}>{stats.totalExecutions}</Typography>
                  <Typography variant="caption" color="text.secondary">Total</Typography>
                </Box>
                <Box sx={{ textAlign: 'center' }}>
                  <Typography variant="h5" sx={{ fontWeight: 700, color: 'success.main' }}>{stats.completed}</Typography>
                  <Typography variant="caption" color="text.secondary">Completed</Typography>
                </Box>
                <Box sx={{ textAlign: 'center' }}>
                  <Typography variant="h5" sx={{ fontWeight: 700, color: 'error.main' }}>{stats.failed}</Typography>
                  <Typography variant="caption" color="text.secondary">Failed</Typography>
                </Box>
                <Box sx={{ textAlign: 'center' }}>
                  <Typography variant="h5" sx={{ fontWeight: 700, color: 'warning.main' }}>{stats.successRate}%</Typography>
                  <Typography variant="caption" color="text.secondary">Success Rate</Typography>
                </Box>
              </Box>
            )}
          </Collapse>
        </Paper>
      )}

      {/* Executions table */}
      {executions.length === 0 ? (
        <Paper sx={{ p: 3, textAlign: 'center', border: '1px solid', borderColor: 'divider' }}>
          <Typography variant="body2" color="text.secondary">No executions yet.</Typography>
        </Paper>
      ) : (
        <TableContainer component={Paper} elevation={0} sx={{ border: '1px solid', borderColor: 'divider', borderRadius: 3 }}>
          <Table size="small">
            <TableHead>
              <TableRow>
                <TableCell sx={{ fontWeight: 600, fontSize: '0.75rem' }}>Status</TableCell>
                <TableCell sx={{ fontWeight: 600, fontSize: '0.75rem' }}>Phone</TableCell>
                <TableCell sx={{ fontWeight: 600, fontSize: '0.75rem' }}>Scheduled</TableCell>
                <TableCell sx={{ fontWeight: 600, fontSize: '0.75rem', display: { xs: 'none', sm: 'table-cell' } }}>Duration</TableCell>
                <TableCell sx={{ fontWeight: 600, fontSize: '0.75rem', display: { xs: 'none', md: 'table-cell' } }}>Error</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {executions.map((exec: any) => (
                <TableRow key={exec.id}>
                  <TableCell>
                    <Chip label={exec.status} size="small" color={statusColors[exec.status] || 'default'} sx={{ fontSize: '0.65rem', height: 22 }} />
                  </TableCell>
                  <TableCell sx={{ fontSize: '0.75rem' }}>{exec.phoneNumber}</TableCell>
                  <TableCell sx={{ fontSize: '0.7rem', color: 'text.secondary' }}>
                    {exec.scheduledAt ? new Date(exec.scheduledAt).toLocaleString(undefined, { timeZone: Intl.DateTimeFormat().resolvedOptions().timeZone }) : '-'}
                  </TableCell>
                  <TableCell sx={{ fontSize: '0.75rem', display: { xs: 'none', sm: 'table-cell' } }}>
                    {exec.durationSeconds != null ? `${exec.durationSeconds}s` : '-'}
                  </TableCell>
                  <TableCell sx={{ fontSize: '0.7rem', color: 'error.main', display: { xs: 'none', md: 'table-cell' }, maxWidth: 200, overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>
                    {exec.errorMessage || '-'}
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </TableContainer>
      )}
    </Box>
  );
}
