import { useState, useEffect, useRef } from 'react';
import { UserAgent, UserAgentOptions, Inviter, SessionState, Session, Registerer, RegistererState, TransportState } from 'sip.js';

export interface WebRTCOptions {
  wssServer: string;
  uri: string;
  authorizationUsername?: string;
  authorizationPassword?: string;
  displayName?: string;
  onCallStateChange?: (state: SessionState) => void;
  onIncomingCall?: (session: Session) => void;
}

const RECONNECT_DELAYS = [2000, 5000, 15000, 30000];

export function useWebRTC(options: WebRTCOptions) {
  const [userAgent, setUserAgent] = useState<UserAgent | null>(null);
  const [registerer, setRegisterer] = useState<Registerer | null>(null);
  const [session, setSession] = useState<Session | null>(null);
  const [sessionState, setSessionState] = useState<SessionState>(SessionState.Initial);
  const [isRegistered, setIsRegistered] = useState(false);
  const [isMuted, setIsMuted] = useState(false);
  const [error, setError] = useState<string | null>(null);
  
  const remoteAudioRef = useRef<HTMLAudioElement>(null);

  // Reconnect state refs — avoid stale closures and prevent race conditions
  const uaRef = useRef<UserAgent | null>(null);
  const regRef = useRef<Registerer | null>(null);
  const isReconnecting = useRef(false);
  const reconnectAttempt = useRef(0);
  const reconnectTimer = useRef<ReturnType<typeof setTimeout> | null>(null);
  const isCancelled = useRef(false);

  const attemptReconnect = useRef<() => Promise<void>>();

  // Define reconnect logic outside useEffect to avoid stale closures
  attemptReconnect.current = async () => {
    if (isCancelled.current) return;

    const ua = uaRef.current;
    const reg = regRef.current;
    if (!ua || !reg) return;

    const delay = RECONNECT_DELAYS[Math.min(reconnectAttempt.current, RECONNECT_DELAYS.length - 1)];
    reconnectAttempt.current++;

    reconnectTimer.current = setTimeout(async () => {
      if (isCancelled.current) return;

      try {
        console.log(`[SIP] Reconnect attempt ${reconnectAttempt.current}`);
        await ua.transport.connect();
        
        if (isCancelled.current) return;
        
        console.log('[SIP] Transport reconnected - registering');
        await reg.register();
        
        console.log('[SIP] Registered successfully');
        reconnectAttempt.current = 0;
        isReconnecting.current = false;
      } catch (e) {
        if (!isCancelled.current) {
          console.log(`[SIP] Reconnect failed - retrying in ${delay}ms`);
          attemptReconnect.current?.();
        } else {
          isReconnecting.current = false;
        }
      }
    }, delay);
  };

  useEffect(() => {
    if (!options.wssServer || !options.uri) return;

    // Reset cancel flag for this effect instance
    isCancelled.current = false;
    isReconnecting.current = false;
    reconnectAttempt.current = 0;
    if (reconnectTimer.current) {
      clearTimeout(reconnectTimer.current);
      reconnectTimer.current = null;
    }

    let ua: UserAgent;
    try {
      const uri = UserAgent.makeURI(options.uri);
      if (!uri) throw new Error("Invalid URI");

      const uaOptions: UserAgentOptions = {
        uri: uri,
        transportOptions: {
          server: options.wssServer,
        },
        sessionDescriptionHandlerFactoryOptions: {
          peerConnectionConfiguration: {
            iceServers: [
              { urls: ['stun:stun.l.google.com:19302', 'stun:stun1.l.google.com:19302'] }
            ]
          }
        },
        authorizationPassword: options.authorizationPassword,
        authorizationUsername: options.authorizationUsername,
        displayName: options.displayName,
        delegate: {
          onInvite: (invitation) => {
            if (options.onIncomingCall) {
              options.onIncomingCall(invitation);
            }
          },
        },
      };

      ua = new UserAgent(uaOptions);
      uaRef.current = ua;
      setUserAgent(ua);

      ua.start().then(() => {
        if (isCancelled.current) return;

        const reg = new Registerer(ua);
        regRef.current = reg;
        setRegisterer(reg);
        
        reg.stateChange.addListener((state) => {
          console.log(`[SIP] Registration state: ${state}`);
          setIsRegistered(state === RegistererState.Registered);
        });

        reg.register().catch((error: any) => {
          console.error("[SIP] Failed to register:", error);
        });

        // Monitor transport for disconnection
        ua.transport.stateChange.addListener((state) => {
          if (isCancelled.current) return;
          
          console.log(`[SIP] Transport state: ${state}`);
          
          if (state === TransportState.Disconnected && !isReconnecting.current) {
            console.log('[SIP] Transport disconnected - initiating reconnect');
            isReconnecting.current = true;
            reconnectAttempt.current = 0;
            attemptReconnect.current?.();
          }
        });
      }).catch((error: any) => {
        console.error("[SIP] Failed to start UserAgent:", error);
      });
    } catch (e) {
      console.error('[SIP]', e);
    }

    return () => {
      isCancelled.current = true;
      if (reconnectTimer.current) {
        clearTimeout(reconnectTimer.current);
        reconnectTimer.current = null;
      }
      isReconnecting.current = false;
      reconnectAttempt.current = 0;
      uaRef.current = null;
      regRef.current = null;
      if (ua) {
        ua.stop();
      }
    };
  }, [options.wssServer, options.uri]);

  const call = async (targetUri: string) => {
    if (!userAgent) return;
    setError(null);
    
    const target = UserAgent.makeURI(targetUri);
    if (!target) return;

    const inviter = new Inviter(userAgent, target, {
      sessionDescriptionHandlerOptions: {
        constraints: { audio: true, video: false }
      }
    });

    inviter.stateChange.addListener((state) => {
      console.log(`[WebRTC] Session state changed to: ${state}`);
      setSessionState(state);
      
      if (state === SessionState.Terminated) {
        // If it terminated quickly, check if there was a response code
        const response = (inviter as any)._response;
        if (response && response.message && response.message.statusCode) {
          const code = response.message.statusCode;
          const reason = response.message.reasonPhrase;
          if (code >= 400) {
            setError(`Error de llamada en PBX: ${code} ${reason}`);
          }
        } else {
           // Maybe no response, just terminated
        }
      }

      if (options.onCallStateChange) {
        options.onCallStateChange(state);
      }
    });

    inviter.delegate = {
      onSessionDescriptionHandler: (sdh: any) => {
        const pc = sdh.peerConnection;
        if (pc) {
          pc.addEventListener('track', (e: any) => {
            if (remoteAudioRef.current && e.streams && e.streams[0]) {
              remoteAudioRef.current.srcObject = e.streams[0];
              remoteAudioRef.current.volume = 2.0; // Boost volume for satellite audio
              remoteAudioRef.current.play().catch((err: any) => console.error("Error playing audio", err));
            }
          });
        }
      }
    };

    try {
      await inviter.invite();
      setSession(inviter);
    } catch (e: any) {
      console.error("Failed to invite:", e);
      let errorMsg = "Error al iniciar la llamada.";
      if (e.message && e.message.includes('getUserMedia')) {
        errorMsg = "Permiso de micrófono denegado o no disponible. Para usar WebRTC, debes acceder por HTTPS o darle permisos al navegador.";
      } else if (e.message) {
        errorMsg = `Error: ${e.message}`;
      }
      setError(errorMsg);
      setSessionState(SessionState.Terminated);
    }
  };

  const hangup = () => {
    if (session) {
      switch (session.state) {
        case SessionState.Establishing:
          if (session instanceof Inviter) {
            session.cancel();
          }
          break;
        case SessionState.Established:
          session.bye();
          break;
      }
    }
  };

  const toggleMute = () => {
    if (session && session.sessionDescriptionHandler) {
      const pc = (session.sessionDescriptionHandler as any).peerConnection;
      if (pc) {
        pc.getSenders().forEach((sender: any) => {
          if (sender.track && sender.track.kind === 'audio') {
            sender.track.enabled = isMuted; // Toggle to whatever it wasn't
          }
        });
        setIsMuted(!isMuted);
      }
    }
  };

  return {
    isRegistered,
    sessionState,
    session,
    remoteAudioRef,
    isMuted,
    error,
    clearError: () => setError(null),
    call,
    hangup,
    toggleMute
  };
}
