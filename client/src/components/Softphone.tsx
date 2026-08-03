import React, { useState, useEffect, useRef } from 'react';
import { UserAgent, Inviter, SessionState, UserAgentOptions, Registerer, UserAgentState } from 'sip.js';
import { useTranslation } from 'react-i18next';
import { Box, Card, CardContent, Typography, Button, TextField, CircularProgress, Alert } from '@mui/material';
import CallIcon from '@mui/icons-material/Call';
import CallEndIcon from '@mui/icons-material/CallEnd';
import SettingsInputAntennaIcon from '@mui/icons-material/SettingsInputAntenna';

export default function Softphone() {
  const { t } = useTranslation();
  
  const [extension, setExtension] = useState(localStorage.getItem('sip_ext') || '100');
  const [password, setPassword] = useState(localStorage.getItem('sip_pwd') || 'secret');
  const [wssUrl, setWssUrl] = useState(localStorage.getItem('sip_wss') || 'wss://asterisk.local:8089/ws');
  
  const [userAgent, setUserAgent] = useState<UserAgent | null>(null);
  const [session, setSession] = useState<Inviter | null>(null);
  const [status, setStatus] = useState<'disconnected' | 'connecting' | 'connected' | 'calling' | 'in-call'>('disconnected');
  const [error, setError] = useState<string | null>(null);
  
  const audioRef = useRef<HTMLAudioElement>(null);

  const handleSaveConfig = () => {
    localStorage.setItem('sip_ext', extension);
    localStorage.setItem('sip_pwd', password);
    localStorage.setItem('sip_wss', wssUrl);
    setError(null);
  };

  const connect = async () => {
    try {
      setStatus('connecting');
      setError(null);
      
      const server = new URL(wssUrl).hostname;
      const uri = UserAgent.makeURI(`sip:${extension}@${server}`);
      
      if (!uri) throw new Error("Invalid URI");

      const options: UserAgentOptions = {
        authorizationPassword: password,
        authorizationUsername: extension,
        transportOptions: {
          server: wssUrl,
        },
        uri: uri,
      };

      const ua = new UserAgent(options);
      
      ua.stateChange.addListener((state: UserAgentState) => {
        if (state === UserAgentState.Started) setStatus('connected');
        if (state === UserAgentState.Stopped) {
          setStatus('disconnected');
          setUserAgent(null);
        }
      });

      await ua.start();
      // Registration can be added here if needed, but for ChanSpy calling, often just being connected is enough.
      // We will register just in case.
      const registerer = new Registerer(ua);
      await registerer.register();
      
      setUserAgent(ua);
      setStatus('connected');
    } catch (err: any) {
      console.error(err);
      setError(err.message || 'Failed to connect');
      setStatus('disconnected');
    }
  };

  const disconnect = () => {
    if (userAgent) {
      userAgent.stop();
    }
  };

  const call = async () => {
    if (!userAgent) return;
    try {
      setStatus('calling');
      setError(null);
      
      const server = new URL(wssUrl).hostname;
      const target = UserAgent.makeURI(`sip:555@${server}`);
      if (!target) throw new Error("Invalid target URI");

      const inviter = new Inviter(userAgent, target, {
        sessionDescriptionHandlerOptions: {
          constraints: { audio: true, video: false }
        }
      });

      inviter.stateChange.addListener((state: SessionState) => {
        if (state === SessionState.Established) {
          setStatus('in-call');
          const remoteStream = new MediaStream();
          const sdh = inviter.sessionDescriptionHandler as any;
          if (sdh && sdh.peerConnection) {
            sdh.peerConnection.getReceivers().forEach((receiver: any) => {
              if (receiver.track) remoteStream.addTrack(receiver.track);
            });
          }
          if (audioRef.current) {
            audioRef.current.srcObject = remoteStream;
            audioRef.current.play();
          }
        }
        if (state === SessionState.Terminated) {
          setStatus('connected');
          setSession(null);
        }
      });

      await inviter.invite();
      setSession(inviter);
    } catch (err: any) {
      console.error(err);
      setError(err.message || 'Failed to call');
      setStatus('connected');
    }
  };

  const hangup = () => {
    if (session) {
      session.bye();
    }
  };

  return (
    <Card elevation={2} sx={{ height: '100%', display: 'flex', flexDirection: 'column' }}>
      <CardContent sx={{ flex: 1, display: 'flex', flexDirection: 'column' }}>
        <Typography variant="h6" sx={{ fontWeight: 700, mb: 1, display: 'flex', alignItems: 'center', gap: 1 }}>
          <SettingsInputAntennaIcon color="primary" /> {t('softphone.title')}
        </Typography>
        
        <Alert severity="info" sx={{ mb: 2 }}>
          {t('softphone.instruction')}
        </Alert>

        {error && <Alert severity="error" sx={{ mb: 2 }}>{error}</Alert>}

        {status === 'disconnected' || status === 'connecting' ? (
          <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
            <TextField label={t('softphone.wssUrl')} size="small" value={wssUrl} onChange={(e) => setWssUrl(e.target.value)} />
            <Box sx={{ display: 'flex', gap: 2 }}>
              <TextField label={t('softphone.extension')} size="small" value={extension} onChange={(e) => setExtension(e.target.value)} />
              <TextField label={t('softphone.password')} size="small" type="password" value={password} onChange={(e) => setPassword(e.target.value)} />
            </Box>
            <Box sx={{ display: 'flex', gap: 1 }}>
              <Button variant="outlined" onClick={handleSaveConfig} sx={{ flex: 1 }}>
                {t('softphone.saveConfig')}
              </Button>
              <Button variant="contained" color="primary" onClick={connect} disabled={status === 'connecting'} sx={{ flex: 2 }}>
                {status === 'connecting' ? <CircularProgress size={24} /> : t('softphone.connect')}
              </Button>
            </Box>
          </Box>
        ) : (
          <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2, alignItems: 'center', flex: 1, justifyContent: 'center' }}>
            <Typography variant="body1" color="success.main" sx={{ fontWeight: 600 }}>
              {status === 'connected' ? t('softphone.connected') : t('softphone.inCall') || 'In Call'}
            </Typography>
            
            {status === 'connected' ? (
              <Button 
                variant="contained" 
                color="success" 
                size="large" 
                startIcon={<CallIcon />}
                onClick={call}
                sx={{ borderRadius: 8, py: 1.5, px: 4 }}
              >
                {t('softphone.dial555')}
              </Button>
            ) : (
              <Button 
                variant="contained" 
                color="error" 
                size="large" 
                startIcon={<CallEndIcon />}
                onClick={hangup}
                sx={{ borderRadius: 8, py: 1.5, px: 4 }}
              >
                {t('softphone.hangup')}
              </Button>
            )}

            <Button variant="text" color="inherit" onClick={disconnect} sx={{ mt: 2 }}>
              {t('softphone.disconnect')}
            </Button>
          </Box>
        )}

        {/* Hidden Audio Element for WebRTC */}
        <audio ref={audioRef} autoPlay />
      </CardContent>
    </Card>
  );
}
