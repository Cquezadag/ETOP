import React from 'react';
import {
  DialogTitle,
  DialogContent,
  DialogActions,
  Button,
  Box,
  Typography
} from '@mui/material';
import WarningRoundedIcon from '@mui/icons-material/WarningRounded';
import InfoRoundedIcon from '@mui/icons-material/InfoRounded';
import DeleteOutlineRoundedIcon from '@mui/icons-material/DeleteOutlineRounded';
import GlassModal from './GlassModal';

interface ConfirmModalProps {
  open: boolean;
  title: string;
  content: string;
  confirmText?: string;
  cancelText?: string;
  onConfirm: () => void;
  onCancel: () => void;
  confirmColor?: 'error' | 'success' | 'primary' | 'warning' | 'info';
}

export function ConfirmModal({
  open,
  title,
  content,
  confirmText = 'Confirm',
  cancelText = 'Cancel',
  onConfirm,
  onCancel,
  confirmColor = 'primary'
}: ConfirmModalProps) {
  const isDanger = confirmColor === 'error' || confirmColor === 'warning';

  const icon = isDanger
    ? <DeleteOutlineRoundedIcon sx={{ fontSize: 40, color: 'error.main' }} />
    : <InfoRoundedIcon sx={{ fontSize: 40, color: 'primary.main' }} />;

  return (
    <GlassModal open={open} onClose={onCancel} sx={{ '& .MuiDialog-paper': { minWidth: { xs: '90%', sm: 380 }, maxWidth: 420, borderRadius: 3, overflow: 'hidden' } }} fullScreen={!window.matchMedia('(min-width:600px)').matches}>
      <Box sx={{ display: 'flex', flexDirection: 'column', alignItems: 'center', pt: 4, pb: 1, px: 3 }}>
        <Box sx={{
          width: 64, height: 64, borderRadius: '50%',
          display: 'flex', alignItems: 'center', justifyContent: 'center',
          mb: 2,
          bgcolor: isDanger ? 'rgba(239,68,68,0.08)' : 'rgba(25,118,210,0.08)',
          border: `2px solid ${isDanger ? 'rgba(239,68,68,0.2)' : 'rgba(25,118,210,0.2)'}`,
        }}>
          {icon}
        </Box>
        <Typography variant="h6" sx={{ fontWeight: 700, textAlign: 'center', fontSize: '1.1rem', mb: 0.5 }}>
          {title}
        </Typography>
        <Typography variant="body2" color="text.secondary" sx={{ textAlign: 'center', lineHeight: 1.6, fontSize: '0.9rem', maxWidth: 320 }}>
          {content}
        </Typography>
      </Box>
      <DialogActions sx={{ px: 3, pb: 3, pt: 1, gap: 1.5, justifyContent: 'center' }}>
        <Button onClick={onCancel} color="inherit" variant="outlined" sx={{
          fontWeight: 600, borderRadius: 2, px: 3, textTransform: 'none',
          borderColor: 'divider', color: 'text.secondary',
          '&:hover': { borderColor: 'text.secondary', bgcolor: 'rgba(255,255,255,0.04)' }
        }}>
          {cancelText}
        </Button>
        <Button onClick={onConfirm} color={confirmColor} variant="contained" sx={{
          fontWeight: 600, borderRadius: 2, px: 3, textTransform: 'none',
          boxShadow: 'none',
          '&:hover': { boxShadow: 'none' }
        }}>
          {confirmText}
        </Button>
      </DialogActions>
    </GlassModal>
  );
}
