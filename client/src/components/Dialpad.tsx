import React, { useEffect, useCallback, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Box, Paper, Typography, Button, Chip, Collapse, IconButton, useMediaQuery, useTheme } from '@mui/material';
import PhoneIcon from '@mui/icons-material/Phone';
import MicIcon from '@mui/icons-material/Mic';
import FiberManualRecordIcon from '@mui/icons-material/FiberManualRecord';
import ExpandMoreIcon from '@mui/icons-material/ExpandMore';
import ExpandLessIcon from '@mui/icons-material/ExpandLess';

interface DialpadProps {
  phoneNumber: string;
  setPhoneNumber: React.Dispatch<React.SetStateAction<string>>;
  isInCall: boolean;
  callDuration: number;
  currentPhoneNumber: string;
  onDial: () => void;
  onHangup: () => void;
  isPending: boolean;
  pendingCommand?: string;
  formatDuration: (s: number) => string;
}

export default function Dialpad({
  phoneNumber,
  setPhoneNumber,
  isInCall,
  callDuration,
  currentPhoneNumber,
  onDial,
  onHangup,
  isPending,
  pendingCommand,
  formatDuration,
}: DialpadProps) {
  const { t } = useTranslation();
  const theme = useTheme();
  const isMobile = useMediaQuery(theme.breakpoints.down('sm'));
  const [expanded, setExpanded] = useState(!isMobile);

  const handleKeyDown = useCallback((e: KeyboardEvent) => {
    if (isInCall) return;
    // Don't capture keyboard when user is typing in an input field
    const target = e.target as HTMLElement;
    if (target.tagName === 'INPUT' || target.tagName === 'TEXTAREA' || target.isContentEditable) return;
    const key = e.key;
    if (/^[0-9*#]$/.test(key)) {
      e.preventDefault();
      setPhoneNumber(p => p + key);
    } else if (key === 'Backspace') {
      e.preventDefault();
      setPhoneNumber(p => p.slice(0, -1));
    } else if (key === 'Enter') {
      e.preventDefault();
      onDial();
    }
  }, [isInCall, setPhoneNumber, onDial]);

  useEffect(() => {
    window.addEventListener('keydown', handleKeyDown);
    return () => window.removeEventListener('keydown', handleKeyDown);
  }, [handleKeyDown]);

  // Auto-expand when in call (only on desktop, not mobile to prevent keyboard/layout shift)
  useEffect(() => {
    if (isInCall && !isMobile) setExpanded(true);
  }, [isInCall, isMobile]);

  const keys = ['1','2','3','4','5','6','7','8','9','*','0','#'];

  const dialpadContent = (
    <Box sx={{ animation: 'slide-up 0.2s ease' }}>
      {/* Active call indicator - always reserved space */}
      <Box sx={{ textAlign: 'center', mb: 1, height: 60, display: 'flex', flexDirection: 'column', alignItems: 'center', justifyContent: 'center', opacity: isInCall ? 1 : 0, transition: 'opacity 0.3s ease', overflow: 'hidden' }}>
        <Chip
          icon={<FiberManualRecordIcon sx={{ color: 'success.main', animation: isInCall ? 'pulse-glow 2s ease-in-out infinite' : 'none' }} />}
          label={`${t('dialer.inCall')}${currentPhoneNumber ? ` ${currentPhoneNumber}` : ''}`}
          color="success"
          variant="outlined"
          sx={{ fontWeight: 600, px: 1, fontSize: '0.7rem', maxWidth: '100%' }}
        />
        <Typography variant="h6" sx={{ fontFamily: 'monospace', fontWeight: 800, color: 'success.main', mt: 0.5 }}>
          {isInCall ? formatDuration(callDuration) : '00:00'}
        </Typography>
      </Box>

      {/* Phone number display */}
      <Paper variant="outlined" sx={{ p: 1, mb: 1, textAlign: 'right', minHeight: 36, display: 'flex', alignItems: 'center', justifyContent: 'flex-end', borderRadius: 2, borderColor: 'rgba(255,255,255,0.1)', background: 'rgba(255,255,255,0.03)' }}>
        <Typography variant="body1" sx={{ fontFamily: 'monospace', color: isInCall ? 'success.main' : 'text.primary', fontWeight: 600, letterSpacing: 1 }}>
          {phoneNumber || <span style={{ color: 'var(--text-secondary)', fontWeight: 400 }}>{t('dialer.enterNumber')}</span>}
        </Typography>
      </Paper>

      {/* Preset buttons */}
      <Box sx={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: { xs: 0.5, sm: 0.75 }, mb: 1 }}>
        <Button variant="outlined" size="small" onClick={() => setPhoneNumber('+870776999999')} disabled={isInCall} startIcon={<PhoneIcon />} sx={{ textTransform: 'none', fontSize: '0.7rem', py: 0.6, borderRadius: 2, borderColor: 'divider', '&:hover': { borderColor: 'primary.main', background: 'action.hover' } }}>
          {t('dialer.freeInmarsat')}
        </Button>
        <Button variant="outlined" size="small" onClick={() => setPhoneNumber('+870776591234')} disabled={isInCall} startIcon={<MicIcon />} sx={{ textTransform: 'none', fontSize: '0.7rem', py: 0.6, borderRadius: 2, borderColor: 'divider', '&:hover': { borderColor: 'primary.main', background: 'action.hover' } }}>
          {t('dialer.voicemail')}
        </Button>
      </Box>

      {/* Dialpad grid - compact buttons */}
      <Box sx={{ display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gap: { xs: 0.5, sm: 0.75 }, mb: 1 }}>
        {keys.map(key => (
          <Button
            key={key}
            variant="outlined"
            onClick={() => { if (!isInCall) setPhoneNumber(p => p + key); }}
            disabled={isInCall}
            sx={{
              minWidth: 0,
              py: { xs: 0.6, sm: 0.8 },
              px: 0,
              borderRadius: 2,
              fontSize: { xs: '1rem', sm: '1.1rem' },
              fontWeight: 500,
              borderColor: 'divider',
              color: 'text.primary',
              transition: 'all 0.15s ease',
              '&:hover': { borderColor: 'primary.main', background: 'action.hover', transform: 'scale(1.03)' },
              '&:active': { transform: 'scale(0.97)' },
            }}
          >
            {key}
          </Button>
        ))}
      </Box>

      {/* Action buttons */}
      <Box sx={{ display: 'flex', gap: { xs: 0.5, sm: 0.75 } }}>
        <Button variant="outlined" onClick={() => setPhoneNumber(p => p.slice(0, -1))} disabled={isInCall || !phoneNumber} sx={{ flex: 1, fontSize: '0.7rem', py: 0.6, borderRadius: 2, borderColor: 'divider', '&:hover': { borderColor: 'error.main' } }}>
          &#9003; {t('dialer.del')}
        </Button>
        <Button variant="contained" color={isInCall || (isPending && pendingCommand === 'ATH') ? 'error' : 'primary'} onClick={isInCall ? onHangup : onDial} disabled={(!isInCall && !phoneNumber) || isPending} sx={{ flex: '0 0 auto', width: { xs: 150, sm: 170 }, fontSize: { xs: '0.75rem', sm: '0.8rem' }, fontWeight: 700, py: 0.6, borderRadius: 2, whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis', '&:hover': { transform: 'translateY(-1px)', transition: 'transform 0.15s ease' }, '&:active': { transform: 'scale(0.98)' } }}>
          {isPending ? (pendingCommand === 'ATH' ? t('dialer.hanging') : t('dialer.calling')) : (isInCall ? t('dialer.hangUp') : t('dialer.call'))}
        </Button>
        <Button variant="outlined" onClick={() => setPhoneNumber('')} disabled={isInCall || !phoneNumber} sx={{ flex: 1, fontSize: '0.7rem', py: 0.6, borderRadius: 2, borderColor: 'divider', '&:hover': { borderColor: 'primary.main' } }}>
          {t('dialer.clear')}
        </Button>
      </Box>
    </Box>
  );

  // Mobile: Collapsible card
  if (isMobile) {
    return (
      <Paper
        elevation={0}
        sx={{
          width: '100%',
          border: '1px solid',
          borderColor: isInCall ? 'success.main' : 'divider',
          borderRadius: 3,
          background: isInCall
            ? 'linear-gradient(135deg, rgba(34,197,94,0.08) 0%, rgba(34,197,94,0.02) 100%)'
            : 'background.paper',
          transition: 'all 0.3s ease',
          mb: 2,
        }}
      >
        <Box 
          onClick={() => setExpanded(!expanded)}
          sx={{ 
            p: 1.5, 
            display: 'flex', 
            justifyContent: 'space-between', 
            alignItems: 'center', 
            cursor: 'pointer',
            borderBottom: expanded ? '1px solid' : 'none',
            borderColor: 'divider',
            minHeight: 48,
          }}
        >
          <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, minWidth: 0, flex: 1 }}>
            <PhoneIcon color={isInCall ? "success" : "primary"} fontSize="small" sx={{ flexShrink: 0 }} />
            <Typography variant="body2" sx={{ fontWeight: 600, overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>
              {isInCall ? t('dialer.inCall') : "Dialpad"}
            </Typography>
          </Box>
          <IconButton size="small" disableRipple sx={{ p: 0 }}>
            {expanded ? <ExpandLessIcon /> : <ExpandMoreIcon />}
          </IconButton>
        </Box>
        <Collapse in={expanded} timeout="auto">
          <Box sx={{ p: 1, overflow: 'hidden' }}>
            {dialpadContent}
          </Box>
        </Collapse>
      </Paper>
    );
  }

  // Desktop: full width card
  return (
    <Paper
      elevation={0}
      sx={{
        p: 2,
        width: '100%',
        border: '1px solid',
        borderColor: isInCall ? 'success.main' : 'divider',
        borderRadius: 3,
        background: isInCall
          ? 'linear-gradient(135deg, rgba(34,197,94,0.08) 0%, rgba(34,197,94,0.02) 100%)'
          : 'background.paper',
        transition: 'all 0.3s ease',
      }}
    >
      {dialpadContent}
    </Paper>
  );
}
