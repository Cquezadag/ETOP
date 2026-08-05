import React, { useEffect, useCallback } from 'react';
import { useTranslation } from 'react-i18next';
import { Box, Paper, Typography, Button, Chip } from '@mui/material';
import PhoneIcon from '@mui/icons-material/Phone';
import MicIcon from '@mui/icons-material/Mic';
import FiberManualRecordIcon from '@mui/icons-material/FiberManualRecord';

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

  const handleKeyDown = useCallback((e: KeyboardEvent) => {
    if (isInCall) return;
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

  const keys = ['1','2','3','4','5','6','7','8','9','*','0','#'];

  return (
    <Paper
      elevation={0}
      sx={{
        p: { xs: 2, sm: 2.5 },
        width: { xs: '100%', sm: 360 },
        border: '1px solid',
        borderColor: isInCall ? 'rgba(34,197,94,0.3)' : 'rgba(255,255,255,0.08)',
        borderRadius: 4,
        background: isInCall
          ? 'linear-gradient(135deg, rgba(34,197,94,0.08) 0%, rgba(34,197,94,0.02) 100%)'
          : 'linear-gradient(135deg, rgba(255,255,255,0.05) 0%, rgba(255,255,255,0.02) 100%)',
        transition: 'all 0.3s ease',
      }}
    >
      {/* Active call indicator */}
      {isInCall && (
        <Box sx={{ textAlign: 'center', mb: 2, animation: 'fade-in 0.3s ease' }}>
          <Chip
            icon={<FiberManualRecordIcon sx={{ color: 'success.main', animation: 'pulse-glow 2s ease-in-out infinite' }} />}
            label={`${t('dialer.inCall')}${currentPhoneNumber ? ` ${currentPhoneNumber}` : ''}`}
            color="success"
            variant="outlined"
            sx={{ fontWeight: 600, px: 1 }}
          />
          <Typography variant="h5" sx={{ fontFamily: 'monospace', fontWeight: 800, color: 'success.main', mt: 1 }}>
            {formatDuration(callDuration)}
          </Typography>
        </Box>
      )}

      {/* Phone number display */}
      <Paper
        variant="outlined"
        sx={{
          p: { xs: 1.5, sm: 2 },
          mb: 2,
          textAlign: 'right',
          minHeight: 48,
          display: 'flex',
          alignItems: 'center',
          justifyContent: 'flex-end',
          borderRadius: 3,
          borderColor: 'rgba(255,255,255,0.1)',
          background: 'rgba(255,255,255,0.03)',
        }}
      >
        <Typography variant="h6" sx={{ fontFamily: 'monospace', color: isInCall ? 'success.main' : 'text.primary', fontWeight: 600, letterSpacing: 1 }}>
          {phoneNumber || <span style={{ color: 'var(--text-secondary)', fontWeight: 400 }}>{t('dialer.enterNumber')}</span>}
        </Typography>
      </Paper>

      {/* Preset buttons */}
      <Box sx={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 1, mb: 2 }}>
        <Button
          variant="outlined"
          size="small"
          onClick={() => setPhoneNumber('+870776999999')}
          disabled={isInCall}
          startIcon={<PhoneIcon />}
          sx={{
            textTransform: 'none',
            fontSize: { xs: '0.7rem', sm: '0.75rem' },
            py: 1.2,
            borderRadius: 3,
            borderColor: 'rgba(255,255,255,0.12)',
            '&:hover': { borderColor: 'primary.main', background: 'rgba(59,130,246,0.08)' },
          }}
        >
          {t('dialer.freeInmarsat')}
        </Button>
        <Button
          variant="outlined"
          size="small"
          onClick={() => setPhoneNumber('+870776591234')}
          disabled={isInCall}
          startIcon={<MicIcon />}
          sx={{
            textTransform: 'none',
            fontSize: { xs: '0.7rem', sm: '0.75rem' },
            py: 1.2,
            borderRadius: 3,
            borderColor: 'rgba(255,255,255,0.12)',
            '&:hover': { borderColor: 'primary.main', background: 'rgba(59,130,246,0.08)' },
          }}
        >
          {t('dialer.voicemail')}
        </Button>
      </Box>

      {/* Dialpad grid - pill/circular buttons */}
      <Box sx={{ display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gap: { xs: 1, sm: 1.2 }, mb: 2 }}>
        {keys.map(key => (
          <Button
            key={key}
            variant="outlined"
            onClick={() => { if (!isInCall) setPhoneNumber(p => p + key); }}
            disabled={isInCall}
            sx={{
              minWidth: 0,
              py: { xs: 1.5, sm: 2 },
              borderRadius: '50%',
              aspectRatio: '1',
              fontSize: { xs: '1.1rem', sm: '1.25rem' },
              fontWeight: 500,
              borderColor: 'rgba(255,255,255,0.12)',
              color: 'text.primary',
              transition: 'all 0.15s ease',
              '&:hover': {
                borderColor: 'primary.main',
                background: 'rgba(59,130,246,0.1)',
                transform: 'scale(1.05)',
              },
              '&:active': {
                transform: 'scale(0.95)',
                background: 'rgba(59,130,246,0.15)',
              },
            }}
          >
            {key}
          </Button>
        ))}
      </Box>

      {/* Action buttons */}
      <Box sx={{ display: 'flex', gap: 1 }}>
        <Button
          variant="outlined"
          onClick={() => setPhoneNumber(p => p.slice(0, -1))}
          disabled={isInCall || !phoneNumber}
          sx={{
            flex: 1,
            fontSize: { xs: '0.75rem', sm: '0.875rem' },
            py: 1.2,
            borderRadius: 3,
            borderColor: 'rgba(255,255,255,0.12)',
            '&:hover': { borderColor: 'error.main' },
          }}
        >
          &#9003; {t('dialer.del')}
        </Button>
        <Button
          variant="contained"
          color={isInCall || (isPending && pendingCommand === 'ATH') ? 'error' : 'success'}
          onClick={isInCall ? onHangup : onDial}
          disabled={(!isInCall && !phoneNumber) || isPending}
          sx={{
            flex: 2,
            fontSize: { xs: '0.875rem', sm: '1rem' },
            fontWeight: 700,
            py: 1.2,
            borderRadius: 3,
            transition: 'all 0.2s ease',
            '&:hover': { transform: 'translateY(-1px)' },
            '&:active': { transform: 'scale(0.98)' },
          }}
        >
          {isPending
            ? (pendingCommand === 'ATH' ? t('dialer.hanging') : t('dialer.calling'))
            : (isInCall ? t('dialer.hangUp') : t('dialer.call'))}
        </Button>
        <Button
          variant="outlined"
          onClick={() => setPhoneNumber('')}
          disabled={isInCall || !phoneNumber}
          sx={{
            flex: 1,
            fontSize: { xs: '0.75rem', sm: '0.875rem' },
            py: 1.2,
            borderRadius: 3,
            borderColor: 'rgba(255,255,255,0.12)',
            '&:hover': { borderColor: 'primary.main' },
          }}
        >
          {t('dialer.clear')}
        </Button>
      </Box>
    </Paper>
  );
}
