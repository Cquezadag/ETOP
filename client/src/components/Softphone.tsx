import React, { useEffect, useRef } from 'react';
import { useTranslation } from 'react-i18next';
import { Box, Card, CardContent, Typography, Chip, IconButton, CircularProgress } from '@mui/material';
import SettingsInputAntennaIcon from '@mui/icons-material/SettingsInputAntenna';
import PhoneInTalkIcon from '@mui/icons-material/PhoneInTalk';
import PhoneDisabledIcon from '@mui/icons-material/PhoneDisabled';
import VolumeUpIcon from '@mui/icons-material/VolumeUp';
import VolumeOffIcon from '@mui/icons-material/VolumeOff';
import { useAudioStream } from '../hooks/useAudioStream';

interface SoftphoneProps {
  isInCall: boolean;
  activeChannel?: string | null;
}

export default function Softphone({ isInCall, activeChannel }: SoftphoneProps) {
  const { t } = useTranslation();
  const prevIsInCall = useRef(false);

  const { status, error, muted, connect, disconnect, toggleMute } = useAudioStream({});

  useEffect(() => {
    if (isInCall && !prevIsInCall.current && activeChannel) {
      connect(activeChannel);
    } else if (!isInCall && prevIsInCall.current) {
      disconnect();
    }
    prevIsInCall.current = isInCall;
  }, [isInCall, activeChannel, connect, disconnect]);

  const statusColor: Record<string, 'default' | 'info' | 'success' | 'warning' | 'error'> = {
    disconnected: 'default',
    connecting: 'info',
    streaming: 'success',
    error: 'error',
  };

  const statusLabel: Record<string, string> = {
    disconnected: t('softphone.disconnected') || 'Disconnected',
    connecting: t('softphone.connecting') || 'Connecting...',
    streaming: t('softphone.monitoringAudio') || 'Listening...',
    error: t('softphone.error') || 'Error',
  };

  return (
    <Card elevation={2} sx={{ height: '100%', display: 'flex', flexDirection: 'column' }}>
      <CardContent sx={{ flex: 1, display: 'flex', flexDirection: 'column', alignItems: 'center', justifyContent: 'center', gap: 2 }}>
        <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
          <SettingsInputAntennaIcon color="primary" />
          <Typography variant="h6" sx={{ fontWeight: 700 }}>
            {t('softphone.title')}
          </Typography>
        </Box>

        {error && (
          <Typography variant="body2" color="error" sx={{ textAlign: 'center' }}>
            {error}
          </Typography>
        )}

        <Chip
          icon={status === 'streaming' ? <PhoneInTalkIcon /> : status === 'connecting' ? <CircularProgress size={16} /> : <PhoneDisabledIcon />}
          label={statusLabel[status]}
          color={statusColor[status]}
          variant="outlined"
          sx={{ fontWeight: 600, fontSize: '0.9rem', px: 1 }}
        />

        <Typography variant="body2" color="text.secondary" sx={{ textAlign: 'center' }}>
          {isInCall
            ? status === 'streaming'
              ? (t('softphone.monitoringAudio') || 'Listening to live audio...')
              : (t('softphone.connecting') || 'Connecting to audio stream...')
            : (t('softphone.waiting') || 'Waiting for an active call...')}
        </Typography>

        {status === 'streaming' && (
          <Box sx={{ display: 'flex', flexDirection: 'column', alignItems: 'center', gap: 1 }}>
            <IconButton
              onClick={toggleMute}
              color={muted ? 'error' : 'success'}
              size="large"
              sx={{
                width: 64, height: 64,
                border: '2px solid',
                borderColor: muted ? 'error.main' : 'success.main',
                '&:hover': { borderColor: muted ? 'error.dark' : 'success.dark' }
              }}
            >
              {muted ? <VolumeOffIcon sx={{ fontSize: 32 }} /> : <VolumeUpIcon sx={{ fontSize: 32 }} />}
            </IconButton>
            <Typography variant="body2" color={muted ? 'error' : 'success.main'} sx={{ fontWeight: 600 }}>
              {muted
                ? (t('softphone.clickToUnmute') || 'Click speaker to enable audio')
                : (t('softphone.monitoringAudio') || 'Listening...')}
            </Typography>
          </Box>
        )}

        <audio autoPlay playsInline style={{ display: 'none' }} />
      </CardContent>
    </Card>
  );
}
