import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { api } from '../api/client';
import {
  Box, Typography, Paper, Chip, Table, TableBody, TableCell,
  TableContainer, TableHead, TableRow, Button, IconButton, Collapse
} from '@mui/material';
import ExpandMoreIcon from '@mui/icons-material/ExpandMore';
import ExpandLessIcon from '@mui/icons-material/ExpandLess';

interface ExecutionHistoryProps {
  scheduleId: string;
  scheduleName: string;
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

export default function ExecutionHistory({ scheduleId, scheduleName }: ExecutionHistoryProps) {
  const [showStats, setShowStats] = useState(false);
  const [showAll, setShowAll] = useState(false);

  const { data: executions = [] } = useQuery({
    queryKey: ['scheduleExecutions', scheduleId],
    queryFn: () => api.getScheduleExecutions(scheduleId, showAll ? 100 : 20),
    enabled: !!scheduleId,
  });

  const { data: stats } = useQuery({
    queryKey: ['scheduleStats', scheduleId],
    queryFn: () => api.getScheduleStats(scheduleId),
    enabled: !!scheduleId && showStats,
  });

  return (
    <Paper elevation={0} sx={{ p: 2, border: '1px solid', borderColor: 'divider', borderRadius: 3, background: 'background.paper', mt: 2 }}>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 1 }}>
        <Typography variant="subtitle1" sx={{ fontWeight: 600, fontSize: '0.9rem' }}>
          📊 {scheduleName}
        </Typography>
        <Button size="small" onClick={() => setShowStats(!showStats)} sx={{ fontSize: '0.7rem' }}>
          {showStats ? 'Hide Stats' : 'Show Stats'}
        </Button>
      </Box>

      {/* Stats */}
      <Collapse in={showStats}>
        {stats && (
          <Box sx={{ display: 'grid', gridTemplateColumns: 'repeat(4, 1fr)', gap: 2, mb: 2, p: 1.5, bgcolor: 'action.hover', borderRadius: 2 }}>
            <Box sx={{ textAlign: 'center' }}>
              <Typography variant="h6" sx={{ fontWeight: 700, color: 'primary.main' }}>{stats.totalExecutions}</Typography>
              <Typography variant="caption" color="text.secondary">Total</Typography>
            </Box>
            <Box sx={{ textAlign: 'center' }}>
              <Typography variant="h6" sx={{ fontWeight: 700, color: 'success.main' }}>{stats.completed}</Typography>
              <Typography variant="caption" color="text.secondary">Completed</Typography>
            </Box>
            <Box sx={{ textAlign: 'center' }}>
              <Typography variant="h6" sx={{ fontWeight: 700, color: 'error.main' }}>{stats.failed}</Typography>
              <Typography variant="caption" color="text.secondary">Failed</Typography>
            </Box>
            <Box sx={{ textAlign: 'center' }}>
              <Typography variant="h6" sx={{ fontWeight: 700, color: 'warning.main' }}>{stats.successRate}%</Typography>
              <Typography variant="caption" color="text.secondary">Success</Typography>
            </Box>
          </Box>
        )}
      </Collapse>

      {/* Executions */}
      {executions.length === 0 ? (
        <Typography variant="body2" color="text.secondary" sx={{ textAlign: 'center', py: 2 }}>
          No executions yet.
        </Typography>
      ) : (
        <>
          <TableContainer>
            <Table size="small">
              <TableHead>
                <TableRow>
                  <TableCell sx={{ fontWeight: 600, fontSize: '0.7rem' }}>Status</TableCell>
                  <TableCell sx={{ fontWeight: 600, fontSize: '0.7rem' }}>Phone</TableCell>
                  <TableCell sx={{ fontWeight: 600, fontSize: '0.7rem' }}>Date</TableCell>
                  <TableCell sx={{ fontWeight: 600, fontSize: '0.7rem', display: { xs: 'none', sm: 'table-cell' } }}>Duration</TableCell>
                  <TableCell sx={{ fontWeight: 600, fontSize: '0.7rem', display: { xs: 'none', md: 'table-cell' } }}>Channel</TableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {executions.map((exec: any) => (
                  <TableRow key={exec.id}>
                    <TableCell>
                      <Chip label={exec.status} size="small" color={statusColors[exec.status] || 'default'} sx={{ fontSize: '0.6rem', height: 20 }} />
                    </TableCell>
                    <TableCell sx={{ fontSize: '0.75rem' }}>{exec.phoneNumber}</TableCell>
                    <TableCell sx={{ fontSize: '0.7rem', color: 'text.secondary' }}>
                      {exec.scheduledAt ? new Date(exec.scheduledAt + (exec.scheduledAt.includes('Z') ? '' : 'Z')).toLocaleString() : '-'}
                    </TableCell>
                    <TableCell sx={{ fontSize: '0.75rem', display: { xs: 'none', sm: 'table-cell' } }}>
                      {exec.durationSeconds != null ? `${exec.durationSeconds}s` : '-'}
                    </TableCell>
                    <TableCell sx={{ fontSize: '0.65rem', fontFamily: 'monospace', display: { xs: 'none', md: 'table-cell' }, overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>
                      {exec.asteriskChannel || '-'}
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </TableContainer>
          {executions.length >= 20 && (
            <Box sx={{ textAlign: 'center', mt: 1 }}>
              <Button size="small" onClick={() => setShowAll(!showAll)} sx={{ fontSize: '0.7rem' }}>
                {showAll ? 'Show Less' : `Show All (${executions.length})`}
              </Button>
            </Box>
          )}
        </>
      )}
    </Paper>
  );
}
