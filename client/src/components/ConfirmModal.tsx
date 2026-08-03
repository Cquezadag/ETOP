import React from 'react';
import {
  Dialog,
  DialogTitle,
  DialogContent,
  DialogContentText,
  DialogActions,
  Button
} from '@mui/material';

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
  return (
    <Dialog open={open} onClose={onCancel} sx={{ '& .MuiDialog-paper': { minWidth: { xs: '90%', sm: 400 }, borderRadius: 2 } }} fullScreen={!window.matchMedia('(min-width:600px)').matches}>
      <DialogTitle sx={{ fontWeight: 700, pb: 1 }}>{title}</DialogTitle>
      <DialogContent>
        <DialogContentText sx={{ color: 'text.secondary' }}>
          {content}
        </DialogContentText>
      </DialogContent>
      <DialogActions sx={{ p: 3, pt: 1 }}>
        <Button onClick={onCancel} color="inherit" variant="text" sx={{ fontWeight: 600 }}>
          {cancelText}
        </Button>
        <Button onClick={onConfirm} color={confirmColor} variant="contained" sx={{ fontWeight: 600, boxShadow: 'none' }}>
          {confirmText}
        </Button>
      </DialogActions>
    </Dialog>
  );
}
