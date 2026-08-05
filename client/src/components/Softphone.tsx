import React, { useState, useEffect, useRef, useCallback } from 'react';
import { UserAgent, Inviter, SessionState, UserAgentOptions, Registerer, UserAgentState } from 'sip.js';
import { useTranslation } from 'react-i18next';
import { Box, Card, CardContent, Typography, Chip, CircularProgress, IconButton } from '@mui/material';
import SettingsInputAntennaIcon from '@mui/icons-material/SettingsInputAntenna';
import PhoneInTalkIcon from '@mui/icons-material/PhoneInTalk';
import PhoneDisabledIcon from '@mui/icons-material/PhoneDisabled';
import VolumeUpIcon from '@mui/icons-material/VolumeUp';
import VolumeOffIcon from '@mui/icons-material/VolumeOff';

interface SoftphoneProps {
  isInCall: boolean;
}

type SipStatus = 'disconnected' | 'connecting' | 'connected' | 'monitoring';

export default function Softphone({ isInCall }: SoftphoneProps) {
  const { t } = useTranslation();

  const extension = '1004';
  const password = 'Etop2026!';
  const wssUrl = `wss://${window.location.host}/ws`;

  const [status, setStatus] = useState<SipStatus>('disconnected');
  const [error, setError] = useState<string | null>(null);
  const [muted, setMuted] = useState(false);

  const userAgentRef = useRef<UserAgent | null>(null);
  const sessionRef = useRef<Inviter | null>(null);
  const monitorActiveRef = useRef(false);
  const audioRef = useRef<HTMLAudioElement>(null);

  const cleanupSession = useCallback(() => {
    if (sessionRef.current) {
      try { sessionRef.current.bye(); } catch {}
      sessionRef.current = null;
    }
    monitorActiveRef.current = false;
  }, []);

  const connect = useCallback(async () => {
    if (userAgentRef.current) return;
    try {
      setStatus('connecting');
      setError(null);

      const server = new URL(wssUrl).hostname;
      const uri = UserAgent.makeURI(`sip:${extension}@${server}`);
      if (!uri) throw new Error("Invalid SIP URI");

      const options: UserAgentOptions = {
        authorizationPassword: password,
        authorizationUsername: extension,
        transportOptions: {
          server: wssUrl,
        },
        uri: uri,
        sessionDescriptionHandlerFactoryOptions: {
          peerConnectionConfiguration: {
            iceServers: [
              { urls: 'stun:stun.l.google.com:19302' },
              { urls: 'stun:stun1.l.google.com:19302' },
              { urls: 'turn:openrelay.metered.ca:80', username: 'openrelayproject', credential: 'openrelayproject' },
              { urls: 'turn:openrelay.metered.ca:443', username: 'openrelayproject', credential: 'openrelayproject' },
              { urls: 'turn:openrelay.metered.ca:443?transport=tcp', username: 'openrelayproject', credential: 'openrelayproject' },
            ],
          },
        },
      };

      const ua = new UserAgent(options);

      ua.stateChange.addListener((state: UserAgentState) => {
        if (state === UserAgentState.Started) setStatus('connected');
        if (state === UserAgentState.Stopped) {
          setStatus('disconnected');
          userAgentRef.current = null;
        }
      });

      await ua.start();
      const registerer = new Registerer(ua);
      await registerer.register();

      userAgentRef.current = ua;
      setStatus('connected');
      console.log('[Softphone] SIP registered as', extension);
    } catch (err: any) {
      console.error('SIP connect error:', err);
      setError(err.message || 'Failed to connect');
      setStatus('disconnected');
      userAgentRef.current = null;
    }
  }, [wssUrl, extension, password]);

  const startMonitoring = useCallback(async () => {
    const ua = userAgentRef.current;
    if (!ua || monitorActiveRef.current) return;

    try {
      setError(null);
      const server = new URL(wssUrl).hostname;
      const target = UserAgent.makeURI(`sip:555@${server}`);
      if (!target) throw new Error("Invalid target URI");

      const inviter = new Inviter(ua, target, {
        sessionDescriptionHandlerOptions: {
          constraints: { audio: true, video: false },
        },
      });

      inviter.stateChange.addListener((state: SessionState) => {
        if (state === SessionState.Established) {
          setStatus('monitoring');
          const remoteStream = new MediaStream();
          const sdh = inviter.sessionDescriptionHandler as any;
          if (sdh?.peerConnection) {
            sdh.peerConnection.getReceivers().forEach((r: any) => {
              if (r.track) remoteStream.addTrack(r.track);
            });
          }
          if (audioRef.current) {
            audioRef.current.srcObject = remoteStream;
            audioRef.current.muted = false;
            audioRef.current.play().catch((err) => {
              console.warn('Autoplay blocked, user needs to interact:', err);
              // Browser blocked autoplay - show unmute button
              setMuted(true);
            });
          }
        }
        if (state === SessionState.Terminated) {
          setStatus('connected');
          sessionRef.current = null;
          monitorActiveRef.current = false;
          if (audioRef.current) {
            audioRef.current.srcObject = null;
          }
        }
      });

      await inviter.invite();
      sessionRef.current = inviter;
      monitorActiveRef.current = true;
    } catch (err: any) {
      console.error('SIP monitor error:', err);
      setError(err.message || 'Failed to start monitoring');
      monitorActiveRef.current = false;
    }
  }, [wssUrl]);

  const stopMonitoring = useCallback(() => {
    cleanupSession();
  }, [cleanupSession]);

  const toggleMute = useCallback(() => {
    if (audioRef.current) {
      audioRef.current.muted = !audioRef.current.muted;
      setMuted(audioRef.current.muted);
      // If muted and trying to unmute, also try to play (handles autoplay block)
      if (!audioRef.current.muted && audioRef.current.paused) {
        audioRef.current.play().catch(() => {});
      }
    }
  }, []);

  // Auto-connect on mount, disconnect on unmount
  useEffect(() => {
    connect();
    return () => {
      cleanupSession();
      if (userAgentRef.current) {
        userAgentRef.current.stop();
        userAgentRef.current = null;
      }
    };
  }, []); // eslint-disable-line react-hooks/exhaustive-deps

  // Auto-dial 555 when call becomes active, auto-hangup when call ends
  useEffect(() => {
    console.log('[Softphone] isInCall:', isInCall, 'status:', status);
    if (isInCall && status === 'connected') {
      console.log('[Softphone] Auto-dialing 555...');
      startMonitoring();
    } else if (!isInCall && status === 'monitoring') {
      console.log('[Softphone] Call ended, stopping monitoring...');
      stopMonitoring();
    }
  }, [isInCall, status, startMonitoring, stopMonitoring]);

  const statusColor: Record<SipStatus, 'default' | 'info' | 'success' | 'warning'> = {
    disconnected: 'default',
    connecting: 'info',
    connected: 'success',
    monitoring: 'warning',
  };

  const statusLabel: Record<SipStatus, string> = {
    disconnected: t('softphone.disconnected') || 'Disconnected',
    connecting: t('softphone.connecting') || 'Connecting...',
    connected: t('softphone.connected') || 'Connected',
    monitoring: t('softphone.inCall') || 'Monitoring',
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
          icon={status === 'monitoring' ? <PhoneInTalkIcon /> : status === 'connecting' ? <CircularProgress size={16} /> : <PhoneDisabledIcon />}
          label={statusLabel[status]}
          color={statusColor[status]}
          variant="outlined"
          sx={{ fontWeight: 600, fontSize: '0.9rem', px: 1 }}
        />

        <Typography variant="body2" color="text.secondary" sx={{ textAlign: 'center' }}>
          {isInCall
            ? (t('softphone.autoMonitor') || 'Auto-monitoring active call...')
            : (t('softphone.waiting') || 'Waiting for an active call...')}
        </Typography>

        {status === 'monitoring' && (
          <Box sx={{ display: 'flex', flexDirection: 'column', alignItems: 'center', gap: 1 }}>
            <IconButton 
              onClick={toggleMute} 
              color={muted ? 'error' : 'success'} 
              size="large"
              sx={{ 
                width: 64, 
                height: 64, 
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

        <audio ref={audioRef} autoPlay playsInline controls={status === 'monitoring'} style={{ marginTop: 16, width: '100%', display: status === 'monitoring' ? 'block' : 'none' }} />
      </CardContent>
    </Card>
  );
}
