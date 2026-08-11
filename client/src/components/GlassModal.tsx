import React, { ReactNode } from 'react';
import { Dialog, DialogProps, styled, alpha } from '@mui/material';

const StyledDialog = styled(Dialog)(({ theme }) => ({
  '& .MuiBackdrop-root': {
    backgroundColor: alpha(theme.palette.background.default, 0.4),
    backdropFilter: 'blur(8px)',
  },
  '& .MuiDialog-paper': {
    backgroundColor: alpha(theme.palette.background.paper, 0.6),
    backdropFilter: 'blur(20px)',
    border: `1px solid ${alpha(theme.palette.divider, 0.1)}`,
    borderRadius: 24,
    boxShadow: `0 32px 64px 0 ${alpha(theme.palette.common.black, 0.2)}`,
    backgroundImage: `linear-gradient(135deg, ${alpha(theme.palette.background.paper, 0.4)} 0%, ${alpha(theme.palette.background.paper, 0.1)} 100%)`,
    padding: theme.spacing(1),
  }
}));

export interface GlassModalProps extends DialogProps {
  children: ReactNode;
}

export default function GlassModal({ children, ...props }: GlassModalProps) {
  return (
    <StyledDialog {...props}>
      {children}
    </StyledDialog>
  );
}
